using BookWorm.Chassis.Data.Repository;
using BookWorm.Ordering.WebHooks.Domain.AggregatesModel.DeliveryAggregate;
using BookWorm.Ordering.WebHooks.Domain.AggregatesModel.SubscriptionAggregate;
using BookWorm.Ordering.WebHooks.Infrastructure.Delivery;
using BookWorm.Ordering.WebHooks.Infrastructure.Delivery.Dispatcher;
using BookWorm.Ordering.WebHooks.IntegrationEvents;
using BookWorm.Ordering.WebHooks.IntegrationEvents.EventHandlers;
using Microsoft.Extensions.Logging;
using Wolverine;

namespace BookWorm.Ordering.WebHooks.UnitTests.IntegrationEvents;

public sealed class DeliverWebhookCommandHandlerTests
{
    private readonly Mock<IWebhookDeliveryRepository> _deliveryRepositoryMock = new();
    private readonly Mock<IWebhookDispatcher> _dispatcherMock = new();
    private readonly DeliverWebhookCommandHandler _handler;
    private readonly Mock<ILogger<DeliverWebhookCommandHandler>> _loggerMock = new();
    private readonly Mock<IWebhookSubscriptionRepository> _subscriptionRepositoryMock = new();
    private readonly Mock<IUnitOfWork> _unitOfWorkMock = new();

    public DeliverWebhookCommandHandlerTests()
    {
        _unitOfWorkMock
            .Setup(x => x.SaveEntitiesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _deliveryRepositoryMock.SetupGet(x => x.UnitOfWork).Returns(_unitOfWorkMock.Object);

        _handler = new(
            _deliveryRepositoryMock.Object,
            _subscriptionRepositoryMock.Object,
            _dispatcherMock.Object,
            TimeProvider.System,
            _loggerMock.Object
        );
    }

    [Test]
    public async Task GivenMissingDelivery_WhenDelivering_ThenShouldReturnWithoutDispatch()
    {
        // Act
        await _handler.Handle(
            new(Guid.CreateVersion7()),
            cancellationToken: CancellationToken.None
        );

        // Assert
        _dispatcherMock.Verify(
            x =>
                x.DispatchAsync(
                    It.IsAny<WebhookSubscription>(),
                    It.IsAny<WebhookDelivery>(),
                    It.IsAny<CancellationToken>()
                ),
            Times.Never
        );
    }

    [Test]
    public async Task GivenSucceededDelivery_WhenDelivering_ThenShouldReturnWithoutDispatch()
    {
        // Arrange
        var delivery = new WebhookDelivery(
            WebhookSubscriptionId.From(Guid.CreateVersion7()),
            "evt_done",
            WebhookEventTypes.OrderPlaced,
            "{}"
        );
        delivery.MarkSucceeded(200, DateTime.UtcNow);
        _deliveryRepositoryMock
            .Setup(x => x.GetByIdForUpdateAsync((Guid)delivery.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(delivery);

        // Act
        await _handler.Handle(new((Guid)delivery.Id), cancellationToken: CancellationToken.None);

        // Assert
        _dispatcherMock.Verify(
            x =>
                x.DispatchAsync(
                    It.IsAny<WebhookSubscription>(),
                    It.IsAny<WebhookDelivery>(),
                    It.IsAny<CancellationToken>()
                ),
            Times.Never
        );
    }

    [Test]
    public async Task GivenInactiveSubscription_WhenDelivering_ThenShouldMarkDeadLettered()
    {
        // Arrange
        var subscription = new WebhookSubscription(
            "Partner ERP",
            "https://partner.example.com/hook",
            "whsec_secret1234",
            [WebhookEventTypes.OrderPlaced],
            isActive: false
        );
        var delivery = new WebhookDelivery(
            subscription.Id,
            "evt_inactive",
            WebhookEventTypes.OrderPlaced,
            "{}"
        );
        _deliveryRepositoryMock
            .Setup(x => x.GetByIdForUpdateAsync((Guid)delivery.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(delivery);
        _subscriptionRepositoryMock
            .Setup(x => x.GetByIdAsync((Guid)subscription.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(subscription);

        // Act
        await _handler.Handle(new((Guid)delivery.Id), cancellationToken: CancellationToken.None);

        // Assert
        delivery.Status.ShouldBe(WebhookDeliveryStatus.DeadLettered);
        _dispatcherMock.Verify(
            x =>
                x.DispatchAsync(
                    It.IsAny<WebhookSubscription>(),
                    It.IsAny<WebhookDelivery>(),
                    It.IsAny<CancellationToken>()
                ),
            Times.Never
        );
    }

    [Test]
    public async Task GivenSuccessfulDispatch_WhenDelivering_ThenShouldMarkSucceeded()
    {
        // Arrange
        var subscription = new WebhookSubscription(
            "Partner ERP",
            "https://partner.example.com/hook",
            "whsec_secret1234",
            [WebhookEventTypes.OrderPlaced]
        );
        var delivery = new WebhookDelivery(
            subscription.Id,
            "evt_ok",
            WebhookEventTypes.OrderPlaced,
            "{}"
        );
        _deliveryRepositoryMock
            .Setup(x => x.GetByIdForUpdateAsync((Guid)delivery.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(delivery);
        _subscriptionRepositoryMock
            .Setup(x => x.GetByIdAsync((Guid)subscription.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(subscription);
        _dispatcherMock
            .Setup(x => x.DispatchAsync(subscription, delivery, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new WebhookDispatchResult(true, 202));

        // Act
        await _handler.Handle(new((Guid)delivery.Id), cancellationToken: CancellationToken.None);

        // Assert
        delivery.Status.ShouldBe(WebhookDeliveryStatus.Succeeded);
        delivery.LastResponseStatusCode.ShouldBe(202);
        delivery.DeliveredAt.ShouldNotBeNull();
    }

    [Test]
    public async Task GivenMaxAttemptsReached_WhenDeliveringFails_ThenShouldMarkDeadLetteredAndThrow()
    {
        // Arrange
        var subscription = new WebhookSubscription(
            "Partner ERP",
            "https://partner.example.com/hook",
            "whsec_secret1234",
            [WebhookEventTypes.OrderCancelled]
        );
        var delivery = new WebhookDelivery(
            subscription.Id,
            "evt_dlq",
            WebhookEventTypes.OrderCancelled,
            "{}"
        );
        _deliveryRepositoryMock
            .Setup(x => x.GetByIdForUpdateAsync((Guid)delivery.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(delivery);
        _subscriptionRepositoryMock
            .Setup(x => x.GetByIdAsync((Guid)subscription.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(subscription);
        _dispatcherMock
            .Setup(x => x.DispatchAsync(subscription, delivery, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new WebhookDispatchResult(false, 500, "Server Error"));

        var messageContextMock = new Mock<IMessageContext>();
        messageContextMock
            .SetupGet(x => x.Envelope)
            .Returns(new Envelope(new DeliverWebhookCommand((Guid)delivery.Id)) { Attempts = 4 });

        // Act & Assert
        await Should.ThrowAsync<WebhookDeliveryException>(async () =>
            await _handler.Handle(
                new((Guid)delivery.Id),
                messageContextMock.Object,
                CancellationToken.None
            )
        );

        delivery.Status.ShouldBe(WebhookDeliveryStatus.DeadLettered);
        delivery.LastResponseStatusCode.ShouldBe(500);
    }
}
