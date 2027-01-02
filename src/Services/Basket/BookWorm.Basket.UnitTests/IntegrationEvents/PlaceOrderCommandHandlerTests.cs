using BookWorm.Basket.Domain.AggregatesModel.BasketAggregate;
using BookWorm.Basket.IntegrationEvents.EventHandlers;
using BookWorm.Chassis.EventBus.Idempotency;
using BookWorm.Contracts;
using Microsoft.Extensions.Logging;

namespace BookWorm.Basket.UnitTests.IntegrationEvents;

public sealed class PlaceOrderCommandHandlerTests
{
    private readonly PlaceOrderCommandHandler _handler;
    private readonly Mock<IBasketRepository> _repositoryMock = new();

    public PlaceOrderCommandHandlerTests()
    {
        _handler = new(_repositoryMock.Object);
    }

    [Test]
    public async Task GivenBasketDeletedSuccessfully_WhenConsuming_ThenShouldReturnCompleteEvent()
    {
        // Arrange
        var basketId = Guid.CreateVersion7();
        var orderId = Guid.CreateVersion7();
        const decimal totalMoney = 99.99m;

        var command = new PlaceOrderCommand(
            basketId,
            "John Doe",
            "john@example.com",
            orderId,
            totalMoney
        );

        _repositoryMock
            .Setup(x => x.DeleteBasketAsync(basketId.ToString(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        var publishedEvent = result.ShouldBeOfType<BasketDeletedCompleteIntegrationEvent>();
        publishedEvent.OrderId.ShouldBe(orderId);
        publishedEvent.BasketId.ShouldBe(basketId);
        publishedEvent.TotalMoney.ShouldBe(totalMoney);
    }

    [Test]
    public async Task GivenBasketDeleteFailed_WhenConsuming_ThenShouldReturnFailedEvent()
    {
        // Arrange
        var basketId = Guid.CreateVersion7();
        var orderId = Guid.CreateVersion7();
        const string email = "john@example.com";
        const decimal totalMoney = 50.00m;

        var command = new PlaceOrderCommand(basketId, "John Doe", email, orderId, totalMoney);

        _repositoryMock
            .Setup(x => x.DeleteBasketAsync(basketId.ToString(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        var publishedEvent = result.ShouldBeOfType<BasketDeletedFailedIntegrationEvent>();
        publishedEvent.OrderId.ShouldBe(orderId);
        publishedEvent.BasketId.ShouldBe(basketId);
        publishedEvent.Email.ShouldBe(email);
        publishedEvent.TotalMoney.ShouldBe(totalMoney);
    }

    [Test]
    public async Task GivenDuplicatePlaceOrderCommand_WhenConsuming_ThenShouldReturnCompleteEventWithoutDeletingAgain()
    {
        // Arrange
        var basketId = Guid.CreateVersion7();
        var orderId = Guid.CreateVersion7();
        const decimal totalMoney = 99.99m;

        var command = new PlaceOrderCommand(
            basketId,
            "John Doe",
            "john@example.com",
            orderId,
            totalMoney
        );

        var guardMock = new Mock<IIntegrationEventIdempotencyGuard>();
        guardMock
            .Setup(x =>
                x.TryAcquireAsync(
                    orderId,
                    nameof(PlaceOrderCommandHandler),
                    null,
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(false);

        var handler = new PlaceOrderCommandHandler(_repositoryMock.Object, guardMock.Object);

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        var publishedEvent = result.ShouldBeOfType<BasketDeletedCompleteIntegrationEvent>();
        publishedEvent.OrderId.ShouldBe(orderId);
        publishedEvent.BasketId.ShouldBe(basketId);
        publishedEvent.TotalMoney.ShouldBe(totalMoney);
        _repositoryMock.Verify(
            x => x.DeleteBasketAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never
        );
    }

    [Test]
    public async Task GivenRepositoryThrowsWithIdempotencyGuard_WhenConsuming_ThenShouldReleaseGuardAndRethrow()
    {
        // Arrange
        var basketId = Guid.CreateVersion7();
        var orderId = Guid.CreateVersion7();
        var command = new PlaceOrderCommand(
            basketId,
            "John Doe",
            "john@example.com",
            orderId,
            99.99m
        );

        var guardMock = new Mock<IIntegrationEventIdempotencyGuard>();
        guardMock
            .Setup(x =>
                x.TryAcquireAsync(
                    orderId,
                    nameof(PlaceOrderCommandHandler),
                    null,
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(true);

        _repositoryMock
            .Setup(x => x.DeleteBasketAsync(basketId.ToString(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Redis failure"));

        var handler = new PlaceOrderCommandHandler(_repositoryMock.Object, guardMock.Object);

        // Act
        var act = () => handler.Handle(command, CancellationToken.None);

        // Assert
        await act.ShouldThrowAsync<InvalidOperationException>();
        guardMock.Verify(
            x => x.ReleaseAsync(orderId, nameof(PlaceOrderCommandHandler), CancellationToken.None),
            Times.Once
        );
    }

    [Test]
    public async Task GivenRepositoryThrowsWithoutIdempotencyGuard_WhenConsuming_ThenShouldRethrow()
    {
        // Arrange
        var basketId = Guid.CreateVersion7();
        var orderId = Guid.CreateVersion7();
        var command = new PlaceOrderCommand(
            basketId,
            "John Doe",
            "john@example.com",
            orderId,
            99.99m
        );

        _repositoryMock
            .Setup(x => x.DeleteBasketAsync(basketId.ToString(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Redis failure"));

        // Act
        var act = () => _handler.Handle(command, CancellationToken.None);

        // Assert
        await act.ShouldThrowAsync<InvalidOperationException>();
    }

    [Test]
    public async Task GivenBasketDeleteFailedWithIdempotencyGuard_WhenConsuming_ThenShouldReleaseGuardAndReturnFailedEvent()
    {
        // Arrange
        var basketId = Guid.CreateVersion7();
        var orderId = Guid.CreateVersion7();
        const string email = "john@example.com";
        const decimal totalMoney = 50.00m;

        var command = new PlaceOrderCommand(basketId, "John Doe", email, orderId, totalMoney);

        var guardMock = new Mock<IIntegrationEventIdempotencyGuard>();
        guardMock
            .Setup(x =>
                x.TryAcquireAsync(
                    orderId,
                    nameof(PlaceOrderCommandHandler),
                    null,
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(true);

        _repositoryMock
            .Setup(x => x.DeleteBasketAsync(basketId.ToString(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var handler = new PlaceOrderCommandHandler(_repositoryMock.Object, guardMock.Object);

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        var publishedEvent = result.ShouldBeOfType<BasketDeletedFailedIntegrationEvent>();
        publishedEvent.OrderId.ShouldBe(orderId);
        guardMock.Verify(
            x => x.ReleaseAsync(orderId, nameof(PlaceOrderCommandHandler), CancellationToken.None),
            Times.Once
        );
    }

    [Test]
    public async Task GivenDuplicatePlaceOrderCommandWithDebugLogging_WhenConsuming_ThenShouldLogDebugMessage()
    {
        // Arrange
        var basketId = Guid.CreateVersion7();
        var orderId = Guid.CreateVersion7();
        var command = new PlaceOrderCommand(
            basketId,
            "John Doe",
            "john@example.com",
            orderId,
            99.99m
        );

        var guardMock = new Mock<IIntegrationEventIdempotencyGuard>();
        guardMock
            .Setup(x =>
                x.TryAcquireAsync(
                    orderId,
                    nameof(PlaceOrderCommandHandler),
                    null,
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(false);

        var loggerMock = new Mock<ILogger<PlaceOrderCommandHandler>>();
        loggerMock.Setup(x => x.IsEnabled(LogLevel.Debug)).Returns(true);

        var handler = new PlaceOrderCommandHandler(
            _repositoryMock.Object,
            guardMock.Object,
            loggerMock.Object
        );

        // Act
        await handler.Handle(command, CancellationToken.None);

        // Assert
        loggerMock.Verify(
            x =>
                x.Log(
                    LogLevel.Debug,
                    It.IsAny<EventId>(),
                    It.IsAny<It.IsAnyType>(),
                    It.IsAny<Exception?>(),
                    It.IsAny<Func<It.IsAnyType, Exception?, string>>()
                ),
            Times.Once
        );
    }

    [Test]
    public async Task GivenRepositoryAndReleaseThrow_WhenConsuming_ThenShouldLogErrorAndRethrowOriginal()
    {
        // Arrange
        var basketId = Guid.CreateVersion7();
        var orderId = Guid.CreateVersion7();
        var command = new PlaceOrderCommand(
            basketId,
            "John Doe",
            "john@example.com",
            orderId,
            99.99m
        );

        var guardMock = new Mock<IIntegrationEventIdempotencyGuard>();
        guardMock
            .Setup(x =>
                x.TryAcquireAsync(
                    orderId,
                    nameof(PlaceOrderCommandHandler),
                    null,
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(true);
        guardMock
            .Setup(x =>
                x.ReleaseAsync(orderId, nameof(PlaceOrderCommandHandler), CancellationToken.None)
            )
            .ThrowsAsync(new TimeoutException("Lock release failed"));

        _repositoryMock
            .Setup(x => x.DeleteBasketAsync(basketId.ToString(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Redis failure"));

        var loggerMock = new Mock<ILogger<PlaceOrderCommandHandler>>();
        var handler = new PlaceOrderCommandHandler(
            _repositoryMock.Object,
            guardMock.Object,
            loggerMock.Object
        );

        // Act
        var act = () => handler.Handle(command, CancellationToken.None);

        // Assert
        var ex = await act.ShouldThrowAsync<InvalidOperationException>();
        ex.Message.ShouldBe("Redis failure");
        loggerMock.Verify(
            x =>
                x.Log(
                    LogLevel.Error,
                    It.IsAny<EventId>(),
                    It.IsAny<It.IsAnyType>(),
                    It.IsAny<TimeoutException>(),
                    It.IsAny<Func<It.IsAnyType, Exception?, string>>()
                ),
            Times.Once
        );
    }

    [Test]
    public async Task GivenBasketDeleteFailedAndReleaseThrows_WhenConsuming_ThenShouldLogErrorAndReturnFailedEvent()
    {
        // Arrange
        var basketId = Guid.CreateVersion7();
        var orderId = Guid.CreateVersion7();
        const string email = "john@example.com";
        const decimal totalMoney = 50.00m;
        var command = new PlaceOrderCommand(basketId, "John Doe", email, orderId, totalMoney);

        var guardMock = new Mock<IIntegrationEventIdempotencyGuard>();
        guardMock
            .Setup(x =>
                x.TryAcquireAsync(
                    orderId,
                    nameof(PlaceOrderCommandHandler),
                    null,
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(true);
        guardMock
            .Setup(x =>
                x.ReleaseAsync(orderId, nameof(PlaceOrderCommandHandler), CancellationToken.None)
            )
            .ThrowsAsync(new TimeoutException("Lock release failed"));

        _repositoryMock
            .Setup(x => x.DeleteBasketAsync(basketId.ToString(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var loggerMock = new Mock<ILogger<PlaceOrderCommandHandler>>();
        var handler = new PlaceOrderCommandHandler(
            _repositoryMock.Object,
            guardMock.Object,
            loggerMock.Object
        );

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        var publishedEvent = result.ShouldBeOfType<BasketDeletedFailedIntegrationEvent>();
        publishedEvent.OrderId.ShouldBe(orderId);
        publishedEvent.BasketId.ShouldBe(basketId);
        publishedEvent.Email.ShouldBe(email);
        publishedEvent.TotalMoney.ShouldBe(totalMoney);
        loggerMock.Verify(
            x =>
                x.Log(
                    LogLevel.Error,
                    It.IsAny<EventId>(),
                    It.IsAny<It.IsAnyType>(),
                    It.IsAny<TimeoutException>(),
                    It.IsAny<Func<It.IsAnyType, Exception?, string>>()
                ),
            Times.Once
        );
    }
}
