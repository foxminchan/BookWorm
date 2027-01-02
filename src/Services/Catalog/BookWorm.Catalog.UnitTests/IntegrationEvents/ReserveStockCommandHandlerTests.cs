using BookWorm.Catalog.Domain.AggregatesModel.BookAggregate;
using BookWorm.Catalog.IntegrationEvents.EventHandlers;
using BookWorm.Chassis.Data.Repository;
using BookWorm.Chassis.EventBus.Idempotency;
using BookWorm.Contracts;
using Microsoft.Extensions.Logging;

namespace BookWorm.Catalog.UnitTests.IntegrationEvents;

internal sealed class ReserveStockCommandHandlerTests
{
    [Test]
    [CatalogAutoDataSource]
    internal async Task GivenAvailableStock_WhenReserving_ThenShouldDecrementStockAndReturnReservedEvent(
        [Frozen] Mock<IBookRepository> repositoryMock,
        [Frozen] Mock<IUnitOfWork> unitOfWorkMock,
        Book book,
        Guid bookId,
        Guid orderId,
        Guid basketId
    )
    {
        unitOfWorkMock
            .Setup(u => u.SaveEntitiesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        repositoryMock.Setup(r => r.UnitOfWork).Returns(unitOfWorkMock.Object);
        repositoryMock
            .Setup(r =>
                r.GetByIdsForUpdateAsync(
                    It.Is<IReadOnlyCollection<Guid>>(ids => ids.Contains(bookId)),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(new Dictionary<Guid, Book> { [bookId] = book });

        var itemsJson = OrderLineItemSerializer.Serialize([new(bookId, 3)]);
        var handler = new ReserveStockCommandHandler(repositoryMock.Object);

        var result = await handler.Handle(
            new(orderId, basketId, "john@example.com", 50m, itemsJson),
            CancellationToken.None
        );

        result.ShouldBeOfType<StockReservedIntegrationEvent>();
        book.StockQuantity.ShouldBe(Book.DefaultStockQuantity - 3);
        book.Status.ShouldBe(Status.InStock);
        unitOfWorkMock.Verify(u => u.SaveEntitiesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    [CatalogAutoDataSource]
    internal async Task GivenDuplicateOrderId_WhenReserving_ThenShouldReEmitReservedEventWithoutReservingAgain(
        [Frozen] Mock<IBookRepository> repositoryMock,
        [Frozen] Mock<IUnitOfWork> unitOfWorkMock,
        [Frozen] Mock<IIntegrationEventIdempotencyGuard> idempotencyGuardMock,
        [Frozen] Mock<ILogger<ReserveStockCommandHandler>> loggerMock,
        Guid orderId,
        Guid basketId,
        Guid bookId
    )
    {
        repositoryMock.Setup(r => r.UnitOfWork).Returns(unitOfWorkMock.Object);
        loggerMock.Setup(l => l.IsEnabled(LogLevel.Debug)).Returns(true);
        idempotencyGuardMock
            .Setup(g =>
                g.TryAcquireAsync(
                    orderId,
                    nameof(ReserveStockCommandHandler),
                    It.IsAny<TimeSpan?>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(false);

        var itemsJson = OrderLineItemSerializer.Serialize([new(bookId, 2)]);
        var handler = new ReserveStockCommandHandler(
            repositoryMock.Object,
            loggerMock.Object,
            idempotencyGuardMock.Object
        );

        var result = await handler.Handle(
            new(orderId, basketId, "john@example.com", 50m, itemsJson),
            CancellationToken.None
        );

        var reserved = result.ShouldBeOfType<StockReservedIntegrationEvent>();
        reserved.OrderId.ShouldBe(orderId);
        reserved.BasketId.ShouldBe(basketId);
        reserved.TotalMoney.ShouldBe(50m);
        repositoryMock.Verify(
            r =>
                r.GetByIdsForUpdateAsync(
                    It.IsAny<IReadOnlyCollection<Guid>>(),
                    It.IsAny<CancellationToken>()
                ),
            Times.Never
        );
        unitOfWorkMock.Verify(u => u.SaveEntitiesAsync(It.IsAny<CancellationToken>()), Times.Never);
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
    [CatalogAutoDataSource]
    internal async Task GivenRepositoryThrows_WhenReserving_ThenShouldReleaseIdempotencyLockAndRethrow(
        [Frozen] Mock<IBookRepository> repositoryMock,
        [Frozen] Mock<IIntegrationEventIdempotencyGuard> idempotencyGuardMock,
        Guid orderId,
        Guid basketId,
        Guid bookId
    )
    {
        idempotencyGuardMock
            .Setup(g =>
                g.TryAcquireAsync(
                    orderId,
                    nameof(ReserveStockCommandHandler),
                    It.IsAny<TimeSpan?>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(true);
        repositoryMock
            .Setup(r =>
                r.GetByIdsForUpdateAsync(
                    It.Is<IReadOnlyCollection<Guid>>(ids => ids.Contains(bookId)),
                    It.IsAny<CancellationToken>()
                )
            )
            .ThrowsAsync(new InvalidOperationException("Database failure"));

        var itemsJson = OrderLineItemSerializer.Serialize([new(bookId, 1)]);
        var handler = new ReserveStockCommandHandler(
            repositoryMock.Object,
            idempotencyGuard: idempotencyGuardMock.Object
        );

        await Should.ThrowAsync<InvalidOperationException>(async () =>
            await handler.Handle(
                new(orderId, basketId, "john@example.com", 50m, itemsJson),
                CancellationToken.None
            )
        );

        idempotencyGuardMock.Verify(
            g =>
                g.ReleaseAsync(orderId, nameof(ReserveStockCommandHandler), CancellationToken.None),
            Times.Once
        );
    }

    [Test]
    [CatalogAutoDataSource]
    internal async Task GivenReleaseLockThrows_WhenReservingFails_ThenShouldLogErrorAndRethrowOriginal(
        [Frozen] Mock<IBookRepository> repositoryMock,
        [Frozen] Mock<IIntegrationEventIdempotencyGuard> idempotencyGuardMock,
        [Frozen] Mock<ILogger<ReserveStockCommandHandler>> loggerMock,
        Guid orderId,
        Guid basketId,
        Guid bookId
    )
    {
        idempotencyGuardMock
            .Setup(g =>
                g.TryAcquireAsync(
                    orderId,
                    nameof(ReserveStockCommandHandler),
                    It.IsAny<TimeSpan?>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(true);
        idempotencyGuardMock
            .Setup(g =>
                g.ReleaseAsync(orderId, nameof(ReserveStockCommandHandler), CancellationToken.None)
            )
            .ThrowsAsync(new IOException("Redis unavailable"));
        repositoryMock
            .Setup(r =>
                r.GetByIdsForUpdateAsync(
                    It.Is<IReadOnlyCollection<Guid>>(ids => ids.Contains(bookId)),
                    It.IsAny<CancellationToken>()
                )
            )
            .ThrowsAsync(new InvalidOperationException("Database failure"));

        var itemsJson = OrderLineItemSerializer.Serialize([new(bookId, 1)]);
        var handler = new ReserveStockCommandHandler(
            repositoryMock.Object,
            loggerMock.Object,
            idempotencyGuardMock.Object
        );

        await Should.ThrowAsync<InvalidOperationException>(async () =>
            await handler.Handle(
                new(orderId, basketId, "john@example.com", 50m, itemsJson),
                CancellationToken.None
            )
        );

        loggerMock.Verify(
            x =>
                x.Log(
                    LogLevel.Error,
                    It.IsAny<EventId>(),
                    It.IsAny<It.IsAnyType>(),
                    It.IsAny<IOException>(),
                    It.IsAny<Func<It.IsAnyType, Exception?, string>>()
                ),
            Times.Once
        );
    }

    [Test]
    [CatalogAutoDataSource]
    internal async Task GivenInsufficientStock_WhenReserving_ThenShouldNotSaveAndReturnFailedEvent(
        [Frozen] Mock<IBookRepository> repositoryMock,
        [Frozen] Mock<IUnitOfWork> unitOfWorkMock,
        Book book,
        Guid bookId,
        Guid orderId,
        Guid basketId
    )
    {
        repositoryMock.Setup(r => r.UnitOfWork).Returns(unitOfWorkMock.Object);
        repositoryMock
            .Setup(r =>
                r.GetByIdsForUpdateAsync(
                    It.Is<IReadOnlyCollection<Guid>>(ids => ids.Contains(bookId)),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(new Dictionary<Guid, Book> { [bookId] = book });

        var itemsJson = OrderLineItemSerializer.Serialize([
            new(bookId, Book.DefaultStockQuantity + 1),
        ]);
        var handler = new ReserveStockCommandHandler(repositoryMock.Object);

        var result = await handler.Handle(
            new(orderId, basketId, "john@example.com", 50m, itemsJson),
            CancellationToken.None
        );

        result.ShouldBeOfType<StockReservationFailedIntegrationEvent>();
        book.StockQuantity.ShouldBe(Book.DefaultStockQuantity);
        unitOfWorkMock.Verify(u => u.SaveEntitiesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    [CatalogAutoDataSource]
    internal async Task GivenEmptyItems_WhenReserving_ThenShouldReturnReservedEventWithoutSaving(
        [Frozen] Mock<IBookRepository> repositoryMock,
        [Frozen] Mock<IUnitOfWork> unitOfWorkMock,
        Guid orderId,
        Guid basketId
    )
    {
        repositoryMock.Setup(r => r.UnitOfWork).Returns(unitOfWorkMock.Object);
        var itemsJson = OrderLineItemSerializer.Serialize([]);
        var handler = new ReserveStockCommandHandler(repositoryMock.Object);

        var result = await handler.Handle(
            new(orderId, basketId, "john@example.com", 50m, itemsJson),
            CancellationToken.None
        );

        result.ShouldBeOfType<StockReservedIntegrationEvent>();
        repositoryMock.Verify(
            r =>
                r.GetByIdsForUpdateAsync(
                    It.IsAny<IReadOnlyCollection<Guid>>(),
                    It.IsAny<CancellationToken>()
                ),
            Times.Never
        );
        unitOfWorkMock.Verify(u => u.SaveEntitiesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    [CatalogAutoArguments(0)]
    [CatalogAutoArguments(-2)]
    internal async Task GivenNonPositiveQuantity_WhenReserving_ThenShouldReturnFailedEventWithoutSaving(
        int quantity,
        [Frozen] Mock<IBookRepository> repositoryMock,
        [Frozen] Mock<IUnitOfWork> unitOfWorkMock,
        Guid bookId,
        Guid orderId,
        Guid basketId
    )
    {
        repositoryMock.Setup(r => r.UnitOfWork).Returns(unitOfWorkMock.Object);
        var itemsJson = OrderLineItemSerializer.Serialize([new(bookId, quantity)]);
        var handler = new ReserveStockCommandHandler(repositoryMock.Object);

        var result = await handler.Handle(
            new(orderId, basketId, "john@example.com", 50m, itemsJson),
            CancellationToken.None
        );

        result.ShouldBeOfType<StockReservationFailedIntegrationEvent>();
        repositoryMock.Verify(
            r =>
                r.GetByIdsForUpdateAsync(
                    It.IsAny<IReadOnlyCollection<Guid>>(),
                    It.IsAny<CancellationToken>()
                ),
            Times.Never
        );
        unitOfWorkMock.Verify(u => u.SaveEntitiesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    [CatalogAutoDataSource]
    internal async Task GivenMissingBook_WhenReserving_ThenShouldReturnFailedEventWithoutSaving(
        [Frozen] Mock<IBookRepository> repositoryMock,
        [Frozen] Mock<IUnitOfWork> unitOfWorkMock,
        Guid bookId,
        Guid orderId,
        Guid basketId
    )
    {
        repositoryMock.Setup(r => r.UnitOfWork).Returns(unitOfWorkMock.Object);
        repositoryMock
            .Setup(r =>
                r.GetByIdsForUpdateAsync(
                    It.Is<IReadOnlyCollection<Guid>>(ids => ids.Contains(bookId)),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(new Dictionary<Guid, Book>());

        var itemsJson = OrderLineItemSerializer.Serialize([new(bookId, 1)]);
        var handler = new ReserveStockCommandHandler(repositoryMock.Object);

        var result = await handler.Handle(
            new(orderId, basketId, "john@example.com", 50m, itemsJson),
            CancellationToken.None
        );

        result.ShouldBeOfType<StockReservationFailedIntegrationEvent>();
        unitOfWorkMock.Verify(u => u.SaveEntitiesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }
}
