using BookWorm.Basket.Configurations;
using BookWorm.Basket.Domain.AggregatesModel.BasketAggregate;
using BookWorm.Basket.Domain.ValueObjects;
using BookWorm.Basket.IntegrationEvents.EventHandlers;
using BookWorm.Chassis.EventBus.Idempotency;
using BookWorm.Contracts;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Wolverine;

namespace BookWorm.Basket.UnitTests.IntegrationEvents;

public sealed class CheckAbandonedBasketsIntegrationEventHandlerTests
{
    private readonly Mock<IMessageBus> _busMock = new();

    private readonly Mock<ILogger<CheckAbandonedBasketsIntegrationEventHandler>> _loggerMock =
        new();

    private readonly Mock<IBasketRepository> _repositoryMock = new();

    [Test]
    public async Task GivenAbandonedBasketWithEmail_WhenHandling_ThenShouldPublishEventAndMarkReminderSent()
    {
        // Arrange
        var customerId = Guid.CreateVersion7();
        var lastActivity = DateTime.UtcNow.AddHours(-30);
        var basket = CustomerBasket.Rehydrate(
            customerId.ToString(),
            [
                new(BookId.From(Guid.CreateVersion7()), 2),
                new(BookId.From(Guid.CreateVersion7()), 1),
            ],
            "Jane Doe",
            "jane@example.com",
            lastActivity
        );

        var threshold = TimeSpan.FromHours(12);
        var options = Options.Create(
            new AbandonedBasketOptions { AbandonmentThreshold = threshold }
        );

        _repositoryMock
            .Setup(x => x.GetAbandonedBasketsAsync(threshold, It.IsAny<CancellationToken>()))
            .ReturnsAsync([basket]);

        BasketAbandonedIntegrationEvent? publishedEvent = null;
        _busMock
            .Setup(x =>
                x.PublishAsync(
                    It.IsAny<BasketAbandonedIntegrationEvent>(),
                    It.IsAny<DeliveryOptions>()
                )
            )
            .Callback<BasketAbandonedIntegrationEvent, DeliveryOptions?>(
                (evt, _) => publishedEvent = evt
            )
            .Returns(ValueTask.CompletedTask);

        var handler = new CheckAbandonedBasketsIntegrationEventHandler(
            _repositoryMock.Object,
            _busMock.Object,
            _loggerMock.Object,
            options
        );

        // Act
        await handler.Handle(new(), CancellationToken.None);

        // Assert
        publishedEvent.ShouldNotBeNull();
        publishedEvent.BasketId.ShouldBe(customerId);
        publishedEvent.FullName.ShouldBe("Jane Doe");
        publishedEvent.Email.ShouldBe("jane@example.com");
        publishedEvent.ItemCount.ShouldBe(2);
        publishedEvent.TotalQuantity.ShouldBe(3);
        publishedEvent.LastActivityAtUtc.ShouldBe(lastActivity);

        _repositoryMock.Verify(
            x =>
                x.MarkReminderSentAsync(
                    customerId.ToString(),
                    It.IsAny<DateTime>(),
                    It.IsAny<CancellationToken>()
                ),
            Times.Once
        );
    }

    [Test]
    public async Task GivenAbandonedBasketWithoutEmail_WhenHandling_ThenShouldSkipWithoutPublishing()
    {
        // Arrange
        var customerId = Guid.CreateVersion7();
        var basket = CustomerBasket.Rehydrate(
            customerId.ToString(),
            [new(BookId.From(Guid.CreateVersion7()), 1)],
            "Jane Doe",
            null,
            DateTime.UtcNow.AddHours(-30)
        );

        _repositoryMock
            .Setup(x =>
                x.GetAbandonedBasketsAsync(TimeSpan.FromHours(24), It.IsAny<CancellationToken>())
            )
            .ReturnsAsync([basket]);

        var handler = new CheckAbandonedBasketsIntegrationEventHandler(
            _repositoryMock.Object,
            _busMock.Object,
            _loggerMock.Object
        );

        // Act
        await handler.Handle(new(), CancellationToken.None);

        // Assert
        _busMock.Verify(
            x =>
                x.PublishAsync(
                    It.IsAny<BasketAbandonedIntegrationEvent>(),
                    It.IsAny<DeliveryOptions>()
                ),
            Times.Never
        );
        _repositoryMock.Verify(
            x =>
                x.MarkReminderSentAsync(
                    It.IsAny<string>(),
                    It.IsAny<DateTime>(),
                    It.IsAny<CancellationToken>()
                ),
            Times.Never
        );
    }

    [Test]
    public async Task GivenAbandonedBasketWithInvalidGuidId_WhenHandling_ThenShouldSkipWithoutPublishing()
    {
        // Arrange
        var basket = CustomerBasket.Rehydrate(
            "not-a-guid",
            [new(BookId.From(Guid.CreateVersion7()), 1)],
            "Jane Doe",
            "jane@example.com",
            DateTime.UtcNow.AddHours(-30)
        );

        _repositoryMock
            .Setup(x =>
                x.GetAbandonedBasketsAsync(TimeSpan.FromHours(24), It.IsAny<CancellationToken>())
            )
            .ReturnsAsync([basket]);

        var handler = new CheckAbandonedBasketsIntegrationEventHandler(
            _repositoryMock.Object,
            _busMock.Object,
            _loggerMock.Object
        );

        // Act
        await handler.Handle(new(), CancellationToken.None);

        // Assert
        _busMock.Verify(
            x =>
                x.PublishAsync(
                    It.IsAny<BasketAbandonedIntegrationEvent>(),
                    It.IsAny<DeliveryOptions>()
                ),
            Times.Never
        );
        _repositoryMock.Verify(
            x =>
                x.MarkReminderSentAsync(
                    It.IsAny<string>(),
                    It.IsAny<DateTime>(),
                    It.IsAny<CancellationToken>()
                ),
            Times.Never
        );
    }

    [Test]
    public async Task GivenDuplicateEvent_WhenHandling_ThenShouldSkipWithoutScanningBaskets()
    {
        // Arrange
        var message = new CheckAbandonedBasketsIntegrationEvent();
        var guardMock = new Mock<IIntegrationEventIdempotencyGuard>();
        guardMock
            .Setup(x =>
                x.TryAcquireAsync(
                    message.Id,
                    nameof(CheckAbandonedBasketsIntegrationEventHandler),
                    null,
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(false);

        var handler = new CheckAbandonedBasketsIntegrationEventHandler(
            _repositoryMock.Object,
            _busMock.Object,
            _loggerMock.Object,
            idempotencyGuard: guardMock.Object
        );

        // Act
        await handler.Handle(message, CancellationToken.None);

        // Assert
        _repositoryMock.Verify(
            x => x.GetAbandonedBasketsAsync(It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()),
            Times.Never
        );
        _busMock.Verify(
            x =>
                x.PublishAsync(
                    It.IsAny<BasketAbandonedIntegrationEvent>(),
                    It.IsAny<DeliveryOptions>()
                ),
            Times.Never
        );
    }
}
