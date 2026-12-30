using BookWorm.Chassis.Data.Repository;
using BookWorm.Chassis.Data.Specification;
using BookWorm.Ordering.WebHooks.Domain.AggregatesModel.DeliveryAggregate;
using BookWorm.Ordering.WebHooks.Domain.AggregatesModel.SubscriptionAggregate;
using BookWorm.Ordering.WebHooks.IntegrationEvents;
using BookWorm.Ordering.WebHooks.IntegrationEvents.EventHandlers;
using Wolverine;

namespace BookWorm.Ordering.WebHooks.UnitTests.IntegrationEvents;

public sealed class OrderStatusChangedToCancelIntegrationEventHandlerTests
{
    private readonly Mock<IWebhookDeliveryRepository> _deliveryRepositoryMock = new();
    private readonly OrderStatusChangedToCancelIntegrationEventHandler _handler;
    private readonly Mock<IMessageContext> _messageContextMock = new();
    private readonly Mock<IWebhookSubscriptionRepository> _subscriptionRepositoryMock = new();
    private readonly Mock<IUnitOfWork> _unitOfWorkMock = new();

    public OrderStatusChangedToCancelIntegrationEventHandlerTests()
    {
        _unitOfWorkMock
            .Setup(x => x.SaveEntitiesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _deliveryRepositoryMock.SetupGet(x => x.UnitOfWork).Returns(_unitOfWorkMock.Object);
        _deliveryRepositoryMock
            .Setup(x => x.AddAsync(It.IsAny<WebhookDelivery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((WebhookDelivery d, CancellationToken _) => d);

        _handler = new(_subscriptionRepositoryMock.Object, _deliveryRepositoryMock.Object);
    }

    [Test]
    public async Task GivenOrderCancelledEvent_WhenHandling_ThenShouldPersistDeliveryAndPublishCommand()
    {
        // Arrange
        var subscription = new WebhookSubscription(
            "Partner ERP",
            "https://partner.example.com/hook",
            "whsec_secret1234",
            [WebhookEventTypes.OrderCancelled]
        );
        _subscriptionRepositoryMock
            .Setup(x =>
                x.ListAsync(
                    It.IsAny<ISpecification<WebhookSubscription>>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync([subscription]);
        _deliveryRepositoryMock
            .Setup(x =>
                x.GetExistingSubscriptionIdsAsync(
                    It.IsAny<IReadOnlyCollection<WebhookSubscriptionId>>(),
                    It.IsAny<string>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync([]);

        // Act
        await _handler.Handle(
            new(
                Guid.CreateVersion7(),
                Guid.CreateVersion7(),
                "Jane Doe",
                "jane@example.com",
                42.50m
            ),
            _messageContextMock.Object,
            CancellationToken.None
        );

        // Assert
        _deliveryRepositoryMock.Verify(
            x => x.AddAsync(It.IsAny<WebhookDelivery>(), It.IsAny<CancellationToken>()),
            Times.Once
        );
        _messageContextMock.Verify(
            x => x.PublishAsync(It.IsAny<DeliverWebhookCommand>(), It.IsAny<DeliveryOptions?>()),
            Times.Once
        );
    }

    [Test]
    public async Task GivenNoActiveSubscriptions_WhenHandling_ThenShouldSkipPersistence()
    {
        // Arrange
        _subscriptionRepositoryMock
            .Setup(x =>
                x.ListAsync(
                    It.IsAny<ISpecification<WebhookSubscription>>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync([]);

        // Act
        await _handler.Handle(
            new(
                Guid.CreateVersion7(),
                Guid.CreateVersion7(),
                "Jane Doe",
                "jane@example.com",
                42.50m
            ),
            _messageContextMock.Object,
            CancellationToken.None
        );

        // Assert
        _deliveryRepositoryMock.Verify(
            x => x.AddAsync(It.IsAny<WebhookDelivery>(), It.IsAny<CancellationToken>()),
            Times.Never
        );
    }
}
