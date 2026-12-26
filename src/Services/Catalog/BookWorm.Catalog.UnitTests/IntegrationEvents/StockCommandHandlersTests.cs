using BookWorm.Catalog.Domain.AggregatesModel.AuthorAggregate;
using BookWorm.Catalog.Domain.AggregatesModel.BookAggregate;
using BookWorm.Catalog.Domain.AggregatesModel.CategoryAggregate;
using BookWorm.Catalog.Domain.AggregatesModel.PublisherAggregate;
using BookWorm.Catalog.IntegrationEvents.EventHandlers;
using BookWorm.Chassis.Data.Repository;
using BookWorm.Contracts;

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
            .Setup(r => r.GetByIdForUpdateAsync(bookId, false, It.IsAny<CancellationToken>()))
            .ReturnsAsync(book);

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
            .Setup(r => r.GetByIdForUpdateAsync(bookId, false, It.IsAny<CancellationToken>()))
            .ReturnsAsync(book);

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
            .Setup(r => r.GetByIdForUpdateAsync(bookId, false, It.IsAny<CancellationToken>()))
            .ReturnsAsync(book);

        var handler = new ReleaseStockCommandHandler(_repositoryMock.Object);
        await handler.Handle(new(orderId, itemsJson), CancellationToken.None);

        book.StockQuantity.ShouldBe(5);
        book.Status.ShouldBe(Status.InStock);
        _unitOfWorkMock.Verify(u => u.SaveEntitiesAsync(It.IsAny<CancellationToken>()), Times.Once);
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
}
