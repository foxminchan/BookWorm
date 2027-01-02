using BookWorm.Catalog.Domain.AggregatesModel.BookAggregate;
using BookWorm.Catalog.Domain.AggregatesModel.StockAlertAggregate;
using BookWorm.Catalog.Infrastructure;
using BookWorm.Catalog.IntegrationEvents.EventHandlers;
using BookWorm.Chassis.Data.Repository;
using BookWorm.Chassis.Data.Specification;
using BookWorm.Contracts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Wolverine;
using Wolverine.EntityFrameworkCore;

namespace BookWorm.Catalog.UnitTests.IntegrationEvents;

internal sealed class ReleaseStockCommandHandlerTests
{
    [Test]
    [CatalogAutoDataSource]
    internal async Task GivenReservedBook_WhenReleasingStock_ThenShouldRestoreQuantityAndSetInStock(
        [Frozen] Mock<IBookRepository> repositoryMock,
        [Frozen] Mock<IUnitOfWork> unitOfWorkMock,
        Book book,
        Guid bookId,
        Guid orderId
    )
    {
        book.TryReserveStock(Book.DefaultStockQuantity).ShouldBeTrue();
        book.Status.ShouldBe(Status.OutOfStock);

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

        var itemsJson = OrderLineItemSerializer.Serialize([new(bookId, 5)]);
        var handler = new ReleaseStockCommandHandler(repositoryMock.Object);

        await handler.Handle(new(orderId, itemsJson), CancellationToken.None);

        book.StockQuantity.ShouldBe(5);
        book.Status.ShouldBe(Status.InStock);
        unitOfWorkMock.Verify(u => u.SaveEntitiesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    [CatalogAutoDataSource]
    internal async Task GivenEmptyItems_WhenReleasingStock_ThenShouldNotQueryRepositoryOrSave(
        [Frozen] Mock<IBookRepository> repositoryMock,
        [Frozen] Mock<IUnitOfWork> unitOfWorkMock,
        Guid orderId
    )
    {
        repositoryMock.Setup(r => r.UnitOfWork).Returns(unitOfWorkMock.Object);
        var itemsJson = OrderLineItemSerializer.Serialize([]);
        var handler = new ReleaseStockCommandHandler(repositoryMock.Object);

        await handler.Handle(new(orderId, itemsJson), CancellationToken.None);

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
    internal async Task GivenOutOfStockBookWithPendingAlert_WhenReleasingStock_ThenShouldPublishRestockedEvent(
        [Frozen] Mock<IBookRepository> repositoryMock,
        [Frozen] Mock<IUnitOfWork> unitOfWorkMock,
        [Frozen] Mock<IStockAlertRepository> alertRepositoryMock,
        [Frozen] Mock<IMessageBus> messageBusMock,
        Book book,
        Guid orderId
    )
    {
        book.SetStockQuantity(0);
        var alert = new StockAlert(
            book.Id,
            "user-1",
            "Alice Smith",
            "alice@example.com",
            DateTime.UtcNow.AddDays(-1)
        );
        var bookId = (Guid)book.Id;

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

        alertRepositoryMock
            .Setup(x =>
                x.ListAsync(It.IsAny<ISpecification<StockAlert>>(), It.IsAny<CancellationToken>())
            )
            .ReturnsAsync([alert]);

        BookRestockedIntegrationEvent? publishedEvent = null;
        messageBusMock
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

        var itemsJson = OrderLineItemSerializer.Serialize([new(bookId, 4)]);
        var handler = new ReleaseStockCommandHandler(
            repositoryMock.Object,
            alertRepositoryMock.Object,
            messageBusMock.Object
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
    [CatalogAutoArguments(0)]
    [CatalogAutoArguments(-3)]
    internal async Task GivenNonPositiveQuantity_WhenReleasingStock_ThenShouldLogWarningAndSkip(
        int quantity,
        [Frozen] Mock<IBookRepository> repositoryMock,
        [Frozen] Mock<IUnitOfWork> unitOfWorkMock,
        [Frozen] Mock<ILogger<ReleaseStockCommandHandler>> loggerMock,
        Guid bookId,
        Guid orderId
    )
    {
        repositoryMock.Setup(r => r.UnitOfWork).Returns(unitOfWorkMock.Object);
        var itemsJson = OrderLineItemSerializer.Serialize([new(bookId, quantity)]);
        var handler = new ReleaseStockCommandHandler(
            repositoryMock.Object,
            logger: loggerMock.Object
        );

        await handler.Handle(new(orderId, itemsJson), CancellationToken.None);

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
    [CatalogAutoDataSource]
    internal async Task GivenMissingBook_WhenReleasingStock_ThenShouldLogWarningAndSkip(
        [Frozen] Mock<IBookRepository> repositoryMock,
        [Frozen] Mock<IUnitOfWork> unitOfWorkMock,
        [Frozen] Mock<ILogger<ReleaseStockCommandHandler>> loggerMock,
        Guid bookId,
        Guid orderId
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

        var itemsJson = OrderLineItemSerializer.Serialize([new(bookId, 2)]);
        var handler = new ReleaseStockCommandHandler(
            repositoryMock.Object,
            logger: loggerMock.Object
        );

        await handler.Handle(new(orderId, itemsJson), CancellationToken.None);

        unitOfWorkMock.Verify(u => u.SaveEntitiesAsync(It.IsAny<CancellationToken>()), Times.Never);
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
    [CatalogAutoDataSource]
    internal async Task GivenOutboxAndDbContext_WhenReleasingStock_ThenShouldEnrollAndPublishViaOutbox(
        [Frozen] Mock<IBookRepository> repositoryMock,
        [Frozen] Mock<IUnitOfWork> unitOfWorkMock,
        [Frozen] Mock<IStockAlertRepository> alertRepositoryMock,
        [Frozen] Mock<IDbContextOutbox> outboxMock,
        Book book,
        Guid orderId
    )
    {
        book.SetStockQuantity(0);
        var alert = new StockAlert(
            book.Id,
            "user-2",
            "Bob Smith",
            "bob@example.com",
            DateTime.UtcNow.AddDays(-1)
        );
        var bookId = (Guid)book.Id;
        var itemsJson = OrderLineItemSerializer.Serialize([new(bookId, 3)]);

        var dbContext = new CatalogDbContext(
            new DbContextOptionsBuilder<CatalogDbContext>().Options
        );

        try
        {
            repositoryMock
                .Setup(r =>
                    r.GetByIdsForUpdateAsync(
                        It.Is<IReadOnlyCollection<Guid>>(ids => ids.Contains(bookId)),
                        It.IsAny<CancellationToken>()
                    )
                )
                .ReturnsAsync(new Dictionary<Guid, Book> { [bookId] = book });
            unitOfWorkMock
                .Setup(u => u.SaveEntitiesAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(true);
            repositoryMock.Setup(r => r.UnitOfWork).Returns(unitOfWorkMock.Object);

            alertRepositoryMock
                .Setup(x =>
                    x.ListAsync(
                        It.IsAny<ISpecification<StockAlert>>(),
                        It.IsAny<CancellationToken>()
                    )
                )
                .ReturnsAsync([alert]);

            outboxMock
                .Setup(x =>
                    x.PublishAsync(
                        It.IsAny<BookRestockedIntegrationEvent>(),
                        It.IsAny<DeliveryOptions?>()
                    )
                )
                .Returns(ValueTask.CompletedTask);

            var handler = new ReleaseStockCommandHandler(
                repositoryMock.Object,
                alertRepositoryMock.Object,
                outbox: outboxMock.Object,
                dbContext: dbContext
            );

            await handler.Handle(new(orderId, itemsJson), CancellationToken.None);

            outboxMock.Verify(x => x.Enroll(dbContext), Times.Once);
            outboxMock.Verify(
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
