using BookWorm.Catalog.Domain.AggregatesModel.AuthorAggregate;
using BookWorm.Catalog.Domain.AggregatesModel.BookAggregate;
using BookWorm.Catalog.Domain.AggregatesModel.CategoryAggregate;
using BookWorm.Catalog.Domain.AggregatesModel.PublisherAggregate;
using BookWorm.Catalog.Domain.AggregatesModel.StockAlertAggregate;
using BookWorm.Catalog.Infrastructure;
using BookWorm.Catalog.IntegrationEvents.EventHandlers;
using BookWorm.Catalog.UnitTests.Fakers;
using BookWorm.Chassis.Data.Repository;
using BookWorm.Chassis.Data.Specification;
using BookWorm.Chassis.EventBus.Idempotency;
using BookWorm.Contracts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Wolverine;
using Wolverine.EntityFrameworkCore;

namespace BookWorm.Catalog.UnitTests.IntegrationEvents;

public sealed class StockCommandHandlersTests
{
    private readonly Mock<IBookRepository> _repositoryMock = new();
    private readonly Mock<IUnitOfWork> _unitOfWorkMock = new();

    public StockCommandHandlersTests()
    {
        _repositoryMock.Setup(r => r.UnitOfWork).Returns(_unitOfWorkMock.Object);
        _unitOfWorkMock
            .Setup(u => u.SaveEntitiesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
    }

    [Test]
    public async Task GivenAvailableStock_WhenReserving_ThenShouldDecrementStockAndReturnReservedEvent()
    {
        var book = CreateBook();
        var bookId = Guid.CreateVersion7();
        var orderId = Guid.CreateVersion7();
        var basketId = Guid.CreateVersion7();
        var itemsJson = OrderLineItemSerializer.Serialize([new(bookId, 3)]);

        _repositoryMock
            .Setup(r =>
                r.GetByIdsForUpdateAsync(
                    It.Is<IReadOnlyCollection<Guid>>(ids => ids.Contains(bookId)),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(new Dictionary<Guid, Book> { [bookId] = book });

        var handler = new ReserveStockCommandHandler(_repositoryMock.Object);
        var result = await handler.Handle(
            new(orderId, basketId, "john@example.com", 50m, itemsJson),
            CancellationToken.None
        );

        result.ShouldBeOfType<StockReservedIntegrationEvent>();
        book.StockQuantity.ShouldBe(Book.DefaultStockQuantity - 3);
        book.Status.ShouldBe(Status.InStock);
        _unitOfWorkMock.Verify(u => u.SaveEntitiesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task GivenDuplicateOrderId_WhenReserving_ThenShouldReEmitReservedEventWithoutReservingAgain()
    {
        var orderId = Guid.CreateVersion7();
        var basketId = Guid.CreateVersion7();
        var bookId = Guid.CreateVersion7();
        var itemsJson = OrderLineItemSerializer.Serialize([new(bookId, 2)]);
        var idempotencyGuard = new Mock<IIntegrationEventIdempotencyGuard>();
        var loggerMock = new Mock<ILogger<ReserveStockCommandHandler>>();
        loggerMock.Setup(l => l.IsEnabled(LogLevel.Debug)).Returns(true);

        idempotencyGuard
            .Setup(g =>
                g.TryAcquireAsync(
                    orderId,
                    nameof(ReserveStockCommandHandler),
                    It.IsAny<TimeSpan?>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(false);

        var handler = new ReserveStockCommandHandler(
            _repositoryMock.Object,
            loggerMock.Object,
            idempotencyGuard.Object
        );
        var result = await handler.Handle(
            new(orderId, basketId, "john@example.com", 50m, itemsJson),
            CancellationToken.None
        );

        var reserved = result.ShouldBeOfType<StockReservedIntegrationEvent>();
        reserved.OrderId.ShouldBe(orderId);
        reserved.BasketId.ShouldBe(basketId);
        reserved.TotalMoney.ShouldBe(50m);
        _repositoryMock.Verify(
            r =>
                r.GetByIdsForUpdateAsync(
                    It.IsAny<IReadOnlyCollection<Guid>>(),
                    It.IsAny<CancellationToken>()
                ),
            Times.Never
        );
        _unitOfWorkMock.Verify(
            u => u.SaveEntitiesAsync(It.IsAny<CancellationToken>()),
            Times.Never
        );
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
    public async Task GivenRepositoryThrows_WhenReserving_ThenShouldReleaseIdempotencyLockAndRethrow()
    {
        var orderId = Guid.CreateVersion7();
        var basketId = Guid.CreateVersion7();
        var bookId = Guid.CreateVersion7();
        var itemsJson = OrderLineItemSerializer.Serialize([new(bookId, 1)]);
        var idempotencyGuard = new Mock<IIntegrationEventIdempotencyGuard>();

        idempotencyGuard
            .Setup(g =>
                g.TryAcquireAsync(
                    orderId,
                    nameof(ReserveStockCommandHandler),
                    It.IsAny<TimeSpan?>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(true);
        _repositoryMock
            .Setup(r =>
                r.GetByIdsForUpdateAsync(
                    It.Is<IReadOnlyCollection<Guid>>(ids => ids.Contains(bookId)),
                    It.IsAny<CancellationToken>()
                )
            )
            .ThrowsAsync(new InvalidOperationException("Database failure"));

        var handler = new ReserveStockCommandHandler(
            _repositoryMock.Object,
            idempotencyGuard: idempotencyGuard.Object
        );

        await Should.ThrowAsync<InvalidOperationException>(async () =>
            await handler.Handle(
                new(orderId, basketId, "john@example.com", 50m, itemsJson),
                CancellationToken.None
            )
        );

        idempotencyGuard.Verify(
            g =>
                g.ReleaseAsync(orderId, nameof(ReserveStockCommandHandler), CancellationToken.None),
            Times.Once
        );
    }

    [Test]
    public async Task GivenReleaseLockThrows_WhenReservingFails_ThenShouldLogErrorAndRethrowOriginal()
    {
        var orderId = Guid.CreateVersion7();
        var basketId = Guid.CreateVersion7();
        var bookId = Guid.CreateVersion7();
        var itemsJson = OrderLineItemSerializer.Serialize([new(bookId, 1)]);
        var idempotencyGuard = new Mock<IIntegrationEventIdempotencyGuard>();
        var loggerMock = new Mock<ILogger<ReserveStockCommandHandler>>();

        idempotencyGuard
            .Setup(g =>
                g.TryAcquireAsync(
                    orderId,
                    nameof(ReserveStockCommandHandler),
                    It.IsAny<TimeSpan?>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(true);
        idempotencyGuard
            .Setup(g =>
                g.ReleaseAsync(orderId, nameof(ReserveStockCommandHandler), CancellationToken.None)
            )
            .ThrowsAsync(new IOException("Redis unavailable"));
        _repositoryMock
            .Setup(r =>
                r.GetByIdsForUpdateAsync(
                    It.Is<IReadOnlyCollection<Guid>>(ids => ids.Contains(bookId)),
                    It.IsAny<CancellationToken>()
                )
            )
            .ThrowsAsync(new InvalidOperationException("Database failure"));

        var handler = new ReserveStockCommandHandler(
            _repositoryMock.Object,
            loggerMock.Object,
            idempotencyGuard.Object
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
    public async Task GivenInsufficientStock_WhenReserving_ThenShouldNotSaveAndReturnFailedEvent()
    {
        var book = CreateBook();
        var bookId = Guid.CreateVersion7();
        var orderId = Guid.CreateVersion7();
        var basketId = Guid.CreateVersion7();
        var itemsJson = OrderLineItemSerializer.Serialize([
            new(bookId, Book.DefaultStockQuantity + 1),
        ]);

        _repositoryMock
            .Setup(r =>
                r.GetByIdsForUpdateAsync(
                    It.Is<IReadOnlyCollection<Guid>>(ids => ids.Contains(bookId)),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(new Dictionary<Guid, Book> { [bookId] = book });

        var handler = new ReserveStockCommandHandler(_repositoryMock.Object);
        var result = await handler.Handle(
            new(orderId, basketId, "john@example.com", 50m, itemsJson),
            CancellationToken.None
        );

        result.ShouldBeOfType<StockReservationFailedIntegrationEvent>();
        book.StockQuantity.ShouldBe(Book.DefaultStockQuantity);
        _unitOfWorkMock.Verify(
            u => u.SaveEntitiesAsync(It.IsAny<CancellationToken>()),
            Times.Never
        );
    }

    [Test]
    public async Task GivenReservedBook_WhenReleasingStock_ThenShouldRestoreQuantityAndSetInStock()
    {
        var book = CreateBook();
        book.TryReserveStock(Book.DefaultStockQuantity).ShouldBeTrue();
        book.Status.ShouldBe(Status.OutOfStock);

        var bookId = Guid.CreateVersion7();
        var orderId = Guid.CreateVersion7();
        var itemsJson = OrderLineItemSerializer.Serialize([new(bookId, 5)]);

        _repositoryMock
            .Setup(r =>
                r.GetByIdsForUpdateAsync(
                    It.Is<IReadOnlyCollection<Guid>>(ids => ids.Contains(bookId)),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(new Dictionary<Guid, Book> { [bookId] = book });

        var handler = new ReleaseStockCommandHandler(_repositoryMock.Object);
        await handler.Handle(new(orderId, itemsJson), CancellationToken.None);

        book.StockQuantity.ShouldBe(5);
        book.Status.ShouldBe(Status.InStock);
        _unitOfWorkMock.Verify(u => u.SaveEntitiesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task GivenEmptyItems_WhenReserving_ThenShouldReturnReservedEventWithoutSaving()
    {
        var orderId = Guid.CreateVersion7();
        var basketId = Guid.CreateVersion7();
        var itemsJson = OrderLineItemSerializer.Serialize([]);

        var handler = new ReserveStockCommandHandler(_repositoryMock.Object);
        var result = await handler.Handle(
            new(orderId, basketId, "john@example.com", 50m, itemsJson),
            CancellationToken.None
        );

        result.ShouldBeOfType<StockReservedIntegrationEvent>();
        _repositoryMock.Verify(
            r =>
                r.GetByIdsForUpdateAsync(
                    It.IsAny<IReadOnlyCollection<Guid>>(),
                    It.IsAny<CancellationToken>()
                ),
            Times.Never
        );
        _unitOfWorkMock.Verify(
            u => u.SaveEntitiesAsync(It.IsAny<CancellationToken>()),
            Times.Never
        );
    }

    [Test]
    [Arguments(0)]
    [Arguments(-2)]
    public async Task GivenNonPositiveQuantity_WhenReserving_ThenShouldReturnFailedEventWithoutSaving(
        int quantity
    )
    {
        var bookId = Guid.CreateVersion7();
        var orderId = Guid.CreateVersion7();
        var basketId = Guid.CreateVersion7();
        var itemsJson = OrderLineItemSerializer.Serialize([new(bookId, quantity)]);

        var handler = new ReserveStockCommandHandler(_repositoryMock.Object);
        var result = await handler.Handle(
            new(orderId, basketId, "john@example.com", 50m, itemsJson),
            CancellationToken.None
        );

        result.ShouldBeOfType<StockReservationFailedIntegrationEvent>();
        _repositoryMock.Verify(
            r =>
                r.GetByIdsForUpdateAsync(
                    It.IsAny<IReadOnlyCollection<Guid>>(),
                    It.IsAny<CancellationToken>()
                ),
            Times.Never
        );
        _unitOfWorkMock.Verify(
            u => u.SaveEntitiesAsync(It.IsAny<CancellationToken>()),
            Times.Never
        );
    }

    [Test]
    public async Task GivenMissingBook_WhenReserving_ThenShouldReturnFailedEventWithoutSaving()
    {
        var bookId = Guid.CreateVersion7();
        var orderId = Guid.CreateVersion7();
        var basketId = Guid.CreateVersion7();
        var itemsJson = OrderLineItemSerializer.Serialize([new(bookId, 1)]);

        _repositoryMock
            .Setup(r =>
                r.GetByIdsForUpdateAsync(
                    It.Is<IReadOnlyCollection<Guid>>(ids => ids.Contains(bookId)),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(new Dictionary<Guid, Book>());

        var handler = new ReserveStockCommandHandler(_repositoryMock.Object);
        var result = await handler.Handle(
            new(orderId, basketId, "john@example.com", 50m, itemsJson),
            CancellationToken.None
        );

        result.ShouldBeOfType<StockReservationFailedIntegrationEvent>();
        _unitOfWorkMock.Verify(
            u => u.SaveEntitiesAsync(It.IsAny<CancellationToken>()),
            Times.Never
        );
    }

    [Test]
    public async Task GivenEmptyItems_WhenReleasingStock_ThenShouldNotQueryRepositoryOrSave()
    {
        var orderId = Guid.CreateVersion7();
        var itemsJson = OrderLineItemSerializer.Serialize([]);

        var handler = new ReleaseStockCommandHandler(_repositoryMock.Object);
        await handler.Handle(new(orderId, itemsJson), CancellationToken.None);

        _repositoryMock.Verify(
            r =>
                r.GetByIdsForUpdateAsync(
                    It.IsAny<IReadOnlyCollection<Guid>>(),
                    It.IsAny<CancellationToken>()
                ),
            Times.Never
        );
        _unitOfWorkMock.Verify(
            u => u.SaveEntitiesAsync(It.IsAny<CancellationToken>()),
            Times.Never
        );
    }

    private static Book CreateBook()
    {
        return new(
            "Clean Architecture",
            "A guide to software architecture.",
            null,
            25.00m,
            null,
            CategoryId.From(Guid.CreateVersion7()),
            PublisherId.From(Guid.CreateVersion7()),
            [AuthorId.From(Guid.CreateVersion7())]
        );
    }

    [Test]
    public async Task GivenOutOfStockBookWithPendingAlert_WhenReleasingStock_ThenShouldPublishRestockedEvent()
    {
        var book = new BookFaker().Generate(1)[0];
        book.SetStockQuantity(0);

        var alert = new StockAlert(
            book.Id,
            "user-1",
            "Alice Smith",
            "alice@example.com",
            DateTime.UtcNow.AddDays(-1)
        );

        var bookId = (Guid)book.Id;
        var orderId = Guid.CreateVersion7();
        var itemsJson = OrderLineItemSerializer.Serialize([new(bookId, 4)]);

        _repositoryMock
            .Setup(r =>
                r.GetByIdsForUpdateAsync(
                    It.Is<IReadOnlyCollection<Guid>>(ids => ids.Contains(bookId)),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(new Dictionary<Guid, Book> { [bookId] = book });

        var alertRepository = new Mock<IStockAlertRepository>();
        alertRepository
            .Setup(x =>
                x.ListAsync(It.IsAny<ISpecification<StockAlert>>(), It.IsAny<CancellationToken>())
            )
            .ReturnsAsync([alert]);

        BookRestockedIntegrationEvent? publishedEvent = null;
        var messageBus = new Mock<IMessageBus>();
        messageBus
            .Setup(x =>
                x.PublishAsync(
                    It.IsAny<BookRestockedIntegrationEvent>(),
                    It.IsAny<DeliveryOptions>()
                )
            )
            .Callback<BookRestockedIntegrationEvent, DeliveryOptions?>(
                (evt, _) => publishedEvent = evt
            )
            .Returns(ValueTask.CompletedTask);

        var handler = new ReleaseStockCommandHandler(
            _repositoryMock.Object,
            alertRepository.Object,
            messageBus.Object
        );
        await handler.Handle(new(orderId, itemsJson), CancellationToken.None);

        book.StockQuantity.ShouldBe(4);
        book.Status.ShouldBe(Status.InStock);
        publishedEvent.ShouldNotBeNull();
        publishedEvent.BookId.ShouldBe((Guid)book.Id);
        publishedEvent.StockQuantity.ShouldBe(4);
        publishedEvent.Email.ShouldBe("alice@example.com");
        alert.IsPending.ShouldBeFalse();
    }

    [Test]
    [Arguments(0)]
    [Arguments(-3)]
    public async Task GivenNonPositiveQuantity_WhenReleasingStock_ThenShouldLogWarningAndSkip(
        int quantity
    )
    {
        var bookId = Guid.CreateVersion7();
        var orderId = Guid.CreateVersion7();
        var itemsJson = OrderLineItemSerializer.Serialize([new(bookId, quantity)]);
        var loggerMock = new Mock<ILogger<ReleaseStockCommandHandler>>();

        var handler = new ReleaseStockCommandHandler(
            _repositoryMock.Object,
            logger: loggerMock.Object
        );
        await handler.Handle(new(orderId, itemsJson), CancellationToken.None);

        _repositoryMock.Verify(
            r =>
                r.GetByIdsForUpdateAsync(
                    It.IsAny<IReadOnlyCollection<Guid>>(),
                    It.IsAny<CancellationToken>()
                ),
            Times.Never
        );
        _unitOfWorkMock.Verify(
            u => u.SaveEntitiesAsync(It.IsAny<CancellationToken>()),
            Times.Never
        );
        loggerMock.Verify(
            x =>
                x.Log(
                    LogLevel.Warning,
                    It.IsAny<EventId>(),
                    It.IsAny<It.IsAnyType>(),
                    It.IsAny<Exception?>(),
                    It.IsAny<Func<It.IsAnyType, Exception?, string>>()
                ),
            Times.Once
        );
    }

    [Test]
    public async Task GivenMissingBook_WhenReleasingStock_ThenShouldLogWarningAndSkip()
    {
        var bookId = Guid.CreateVersion7();
        var orderId = Guid.CreateVersion7();
        var itemsJson = OrderLineItemSerializer.Serialize([new(bookId, 2)]);
        var loggerMock = new Mock<ILogger<ReleaseStockCommandHandler>>();

        _repositoryMock
            .Setup(r =>
                r.GetByIdsForUpdateAsync(
                    It.Is<IReadOnlyCollection<Guid>>(ids => ids.Contains(bookId)),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(new Dictionary<Guid, Book>());

        var handler = new ReleaseStockCommandHandler(
            _repositoryMock.Object,
            logger: loggerMock.Object
        );
        await handler.Handle(new(orderId, itemsJson), CancellationToken.None);

        _unitOfWorkMock.Verify(
            u => u.SaveEntitiesAsync(It.IsAny<CancellationToken>()),
            Times.Never
        );
        loggerMock.Verify(
            x =>
                x.Log(
                    LogLevel.Warning,
                    It.IsAny<EventId>(),
                    It.IsAny<It.IsAnyType>(),
                    It.IsAny<Exception?>(),
                    It.IsAny<Func<It.IsAnyType, Exception?, string>>()
                ),
            Times.Once
        );
    }

    [Test]
    public async Task GivenOutboxAndDbContext_WhenReleasingStock_ThenShouldEnrollAndPublishViaOutbox()
    {
        var book = new BookFaker().Generate(1)[0];
        book.SetStockQuantity(0);

        var alert = new StockAlert(
            book.Id,
            "user-2",
            "Bob Smith",
            "bob@example.com",
            DateTime.UtcNow.AddDays(-1)
        );

        var bookId = (Guid)book.Id;
        var orderId = Guid.CreateVersion7();
        var itemsJson = OrderLineItemSerializer.Serialize([new(bookId, 3)]);

        _repositoryMock
            .Setup(r =>
                r.GetByIdsForUpdateAsync(
                    It.Is<IReadOnlyCollection<Guid>>(ids => ids.Contains(bookId)),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(new Dictionary<Guid, Book> { [bookId] = book });

        var alertRepository = new Mock<IStockAlertRepository>();
        alertRepository
            .Setup(x =>
                x.ListAsync(It.IsAny<ISpecification<StockAlert>>(), It.IsAny<CancellationToken>())
            )
            .ReturnsAsync([alert]);

        var outbox = new Mock<IDbContextOutbox>();
        outbox
            .Setup(x =>
                x.PublishAsync(
                    It.IsAny<BookRestockedIntegrationEvent>(),
                    It.IsAny<DeliveryOptions?>()
                )
            )
            .Returns(ValueTask.CompletedTask);

        var dbContext = new CatalogDbContext(
            new DbContextOptionsBuilder<CatalogDbContext>().Options
        );

        try
        {
            var handler = new ReleaseStockCommandHandler(
                _repositoryMock.Object,
                alertRepository.Object,
                outbox: outbox.Object,
                dbContext: dbContext
            );

            await handler.Handle(new(orderId, itemsJson), CancellationToken.None);

            outbox.Verify(x => x.Enroll(dbContext), Times.Once);
            outbox.Verify(
                x =>
                    x.PublishAsync(
                        It.IsAny<BookRestockedIntegrationEvent>(),
                        It.IsAny<DeliveryOptions?>()
                    ),
                Times.Once
            );
        }
        finally
        {
            await dbContext.DisposeAsync();
        }
    }
}
