using BookWorm.Contracts;
using Wolverine.Attributes;

namespace BookWorm.Catalog.IntegrationEvents.EventHandlers;

public sealed class ReserveStockCommandHandler(IBookRepository repository)
{
    [WolverineHandler]
    [Deduplicated]
    public async Task<IIntegrationEvent> Handle(
        ReserveStockCommand command,
        CancellationToken cancellationToken
    )
    {
        var items = OrderLineItemSerializer
            .Deserialize(command.ItemsJson)
            .GroupBy(item => item.BookId)
            .Select(group => (BookId: group.Key, Quantity: group.Sum(item => item.Quantity)))
            .OrderBy(item => item.BookId)
            .ToList();

        if (items.Count == 0)
        {
            return new StockReservedIntegrationEvent(
                command.OrderId,
                command.BasketId,
                command.TotalMoney
            );
        }

        List<(Guid BookId, Book Book, int Quantity)> booksToReserve = [];

        foreach (var (bookId, quantity) in items)
        {
            if (quantity <= 0)
            {
                return Fail(command, $"Invalid quantity {quantity} for book {bookId}.");
            }

            var book = await repository.GetByIdForUpdateAsync(
                bookId,
                cancellationToken: cancellationToken
            );

            if (book is null)
            {
                return Fail(command, $"Book {bookId} was not found.");
            }

            if (book.StockQuantity < quantity)
            {
                return Fail(
                    command,
                    $"Insufficient stock for book {bookId}: requested {quantity}, available {book.StockQuantity}."
                );
            }

            booksToReserve.Add((bookId, book, quantity));
        }

        foreach (var (bookId, book, quantity) in booksToReserve)
        {
            if (!book.TryReserveStock(quantity))
            {
                return Fail(
                    command,
                    $"Insufficient stock for book {bookId}: requested {quantity}, available {book.StockQuantity}."
                );
            }
        }

        await repository.UnitOfWork.SaveEntitiesAsync(cancellationToken);

        return new StockReservedIntegrationEvent(
            command.OrderId,
            command.BasketId,
            command.TotalMoney
        );
    }

    private static StockReservationFailedIntegrationEvent Fail(
        ReserveStockCommand command,
        string reason
    )
    {
        return new(command.OrderId, command.BasketId, command.Email, command.TotalMoney, reason);
    }
}
