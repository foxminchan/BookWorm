using BookWorm.Chassis.Data.Repository;
using BookWorm.Ordering.WebHooks.Configurations;
using BookWorm.Ordering.WebHooks.Domain.AggregatesModel.DeliveryAggregate;
using BookWorm.Ordering.WebHooks.Domain.AggregatesModel.SubscriptionAggregate;
using BookWorm.Ordering.WebHooks.Infrastructure.Delivery;
using BookWorm.Ordering.WebHooks.Infrastructure.Delivery.Dispatcher;
using BookWorm.Ordering.WebHooks.IntegrationEvents;
using BookWorm.Ordering.WebHooks.IntegrationEvents.EventHandlers;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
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
            false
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
        var exception = await Should.ThrowAsync<WebhookDeliveryException>(async () =>
            await _handler.Handle(
                new((Guid)delivery.Id),
                messageContextMock.Object,
                CancellationToken.None
            )
        );

        exception.IsRetryable.ShouldBeTrue();
        delivery.Status.ShouldBe(WebhookDeliveryStatus.DeadLettered);
        delivery.LastResponseStatusCode.ShouldBe(500);
    }

    [Test]
    [Arguments(400)]
    [Arguments(401)]
    [Arguments(403)]
    [Arguments(404)]
    [Arguments(410)]
    public async Task GivenNonRetryable4xxFailure_WhenDeliveringOnFirstAttempt_ThenShouldMarkDeadLetteredAndThrowNonRetryable(
        int statusCode
    )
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
            $"evt_{statusCode}",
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
            .ReturnsAsync(
                new WebhookDispatchResult(
                    false,
                    statusCode,
                    $"Partner endpoint returned HTTP {statusCode} (non-retryable).",
                    false
                )
            );

        var messageContextMock = new Mock<IMessageContext>();
        messageContextMock
            .SetupGet(x => x.Envelope)
            .Returns(new Envelope(new DeliverWebhookCommand((Guid)delivery.Id)) { Attempts = 1 });

        // Act & Assert
        var exception = await Should.ThrowAsync<WebhookDeliveryException>(async () =>
            await _handler.Handle(
                new((Guid)delivery.Id),
                messageContextMock.Object,
                CancellationToken.None
            )
        );

        exception.IsRetryable.ShouldBeFalse();
        exception.StatusCode.ShouldBe(statusCode);
        delivery.Status.ShouldBe(WebhookDeliveryStatus.DeadLettered);
        delivery.AttemptCount.ShouldBe(1);
        delivery.LastResponseStatusCode.ShouldBe(statusCode);
    }

    [Test]
    public async Task GivenRetryableFailure_WhenDeliveringOnFirstAttempt_ThenShouldMarkFailedAndThrowRetryable()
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
            "evt_retry",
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
            .ReturnsAsync(
                new WebhookDispatchResult(false, 429, "Partner endpoint returned HTTP 429.")
            );

        var messageContextMock = new Mock<IMessageContext>();
        messageContextMock
            .SetupGet(x => x.Envelope)
            .Returns(new Envelope(new DeliverWebhookCommand((Guid)delivery.Id)) { Attempts = 1 });

        // Act & Assert
        var exception = await Should.ThrowAsync<WebhookDeliveryException>(async () =>
            await _handler.Handle(
                new((Guid)delivery.Id),
                messageContextMock.Object,
                CancellationToken.None
            )
        );

        exception.IsRetryable.ShouldBeTrue();
        exception.StatusCode.ShouldBe(429);
        delivery.Status.ShouldBe(WebhookDeliveryStatus.Failed);
        delivery.AttemptCount.ShouldBe(1);
        delivery.LastResponseStatusCode.ShouldBe(429);
        subscription.ConsecutiveFailureCount.ShouldBe(0);
    }

    [Test]
    public async Task GivenPreviousFailures_WhenDeliverySucceeds_ThenShouldResetConsecutiveFailureCount()
    {
        // Arrange
        var subscription = new WebhookSubscription(
            "Partner ERP",
            "https://partner.example.com/hook",
            "whsec_secret1234",
            [WebhookEventTypes.OrderPlaced]
        );
        subscription.RecordTerminalDeliveryFailure(5, "HTTP 404");

        var delivery = new WebhookDelivery(
            subscription.Id,
            "evt_ok_reset",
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
            .ReturnsAsync(new WebhookDispatchResult(true, 200));

        // Act
        await _handler.Handle(new((Guid)delivery.Id), cancellationToken: CancellationToken.None);

        // Assert
        delivery.Status.ShouldBe(WebhookDeliveryStatus.Succeeded);
        subscription.ConsecutiveFailureCount.ShouldBe(0);
    }

    [Test]
    public async Task GivenThresholdReached_WhenDeliveryDeadLetters_ThenShouldAutoDisableAndLogError()
    {
        // Arrange
        var optionsMonitorMock = new Mock<IOptionsMonitor<WebHooksOptions>>();
        optionsMonitorMock
            .SetupGet(x => x.CurrentValue)
            .Returns(new WebHooksOptions { AutoDisableFailureThreshold = 2 });

        var handler = new DeliverWebhookCommandHandler(
            _deliveryRepositoryMock.Object,
            _subscriptionRepositoryMock.Object,
            _dispatcherMock.Object,
            TimeProvider.System,
            _loggerMock.Object,
            optionsMonitorMock.Object
        );

        var subscription = new WebhookSubscription(
            "Partner ERP",
            "https://partner.example.com/hook",
            "whsec_secret1234",
            [WebhookEventTypes.OrderPlaced]
        );
        subscription.RecordTerminalDeliveryFailure(2, "HTTP 410 Gone");

        var delivery = new WebhookDelivery(
            subscription.Id,
            "evt_auto_disable",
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
            .ReturnsAsync(
                new WebhookDispatchResult(
                    false,
                    410,
                    "Partner endpoint returned HTTP 410 (non-retryable).",
                    false
                )
            );

        // Act
        await Should.ThrowAsync<WebhookDeliveryException>(async () =>
            await handler.Handle(new((Guid)delivery.Id), cancellationToken: CancellationToken.None)
        );

        // Assert
        delivery.Status.ShouldBe(WebhookDeliveryStatus.DeadLettered);
        subscription.IsActive.ShouldBeFalse();
        subscription.ConsecutiveFailureCount.ShouldBe(2);
        subscription.DisabledReason.ShouldBe("Partner endpoint returned HTTP 410 (non-retryable).");
        subscription.DomainEvents.Count.ShouldBe(1);
        _loggerMock.Verify(
            x =>
                x.Log(
                    LogLevel.Error,
                    It.IsAny<EventId>(),
                    It.IsAny<It.IsAnyType>(),
                    It.IsAny<Exception?>(),
                    It.IsAny<Func<It.IsAnyType, Exception?, string>>()
                ),
            Times.Once
        );
    }
}
