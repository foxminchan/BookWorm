using BookWorm.Chassis.EventBus.Idempotency;
using BookWorm.Contracts;
using Wolverine.Attributes;

namespace BookWorm.Catalog.IntegrationEvents.EventHandlers;

public sealed class ReserveStockCommandHandler(
    IBookRepository repository,
    ILogger<ReserveStockCommandHandler>? logger = null,
    IIntegrationEventIdempotencyGuard? idempotencyGuard = null
)
{
    [WolverineHandler]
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

        if (
            idempotencyGuard is not null
            && !await idempotencyGuard.TryAcquireAsync(
                command.OrderId,
                nameof(ReserveStockCommandHandler),
                cancellationToken: cancellationToken
            )
        )
        {
            if (logger?.IsEnabled(LogLevel.Debug) == true)
            {
                logger.LogDebug(
                    "Skipping duplicate ReserveStockCommand for order {OrderId}; re-emitting StockReservedIntegrationEvent",
                    command.OrderId
                );
            }

            return new StockReservedIntegrationEvent(
                command.OrderId,
                command.BasketId,
                command.TotalMoney
            );
        }

        try
        {
            var bookIds = items
                .Where(item => item.Quantity > 0)
                .Select(item => item.BookId)
                .ToArray();

            var booksById =
                bookIds.Length == 0
                    ? new Dictionary<Guid, Book>()
                    : await repository.GetByIdsForUpdateAsync(bookIds, cancellationToken);

            List<(Guid BookId, Book Book, int Quantity)> booksToReserve = [];

            foreach (var (bookId, quantity) in items)
            {
                if (quantity <= 0)
                {
                    await ReleaseLockAsync(command.OrderId);
                    return Fail(command, $"Invalid quantity {quantity} for book {bookId}.");
                }

                if (!booksById.TryGetValue(bookId, out var book))
                {
                    await ReleaseLockAsync(command.OrderId);
                    return Fail(command, $"Book {bookId} was not found.");
                }

                if (book.StockQuantity < quantity)
                {
                    await ReleaseLockAsync(command.OrderId);
                    return Fail(
                        command,
                        $"Insufficient stock for book {bookId}: requested {quantity}, available {book.StockQuantity}."
                    );
                }

                booksToReserve.Add((bookId, book, quantity));
            }

            foreach (var (_, book, quantity) in booksToReserve)
            {
                book.TryReserveStock(quantity);
            }

            await repository.UnitOfWork.SaveEntitiesAsync(cancellationToken);

            return new StockReservedIntegrationEvent(
                command.OrderId,
                command.BasketId,
                command.TotalMoney
            );
        }
        catch
        {
            await ReleaseLockAsync(command.OrderId);
            throw;
        }
    }

    private async Task ReleaseLockAsync(Guid orderId)
    {
        if (idempotencyGuard is null)
        {
            return;
        }

        try
        {
            await idempotencyGuard.ReleaseAsync(
                orderId,
                nameof(ReserveStockCommandHandler),
                CancellationToken.None
            );
        }
        catch (Exception releaseEx)
        {
            logger?.LogError(
                releaseEx,
                "Failed to release idempotency lock for order {OrderId} after ReserveStockCommand failure",
                orderId
            );
        }
    }

    private StockReservationFailedIntegrationEvent Fail(ReserveStockCommand command, string reason)
    {
        logger?.LogWarning(
            "Stock reservation failed for order {OrderId}: {Reason}",
            command.OrderId,
            reason
        );

        return new(command.OrderId, command.BasketId, command.Email, command.TotalMoney, reason);
    }
}
