using BookWorm.Catalog.Features.Books.StockAlerts;
using BookWorm.Contracts;
using Wolverine;
using Wolverine.Attributes;
using Wolverine.EntityFrameworkCore;

namespace BookWorm.Catalog.IntegrationEvents.EventHandlers;

public sealed class ReleaseStockCommandHandler(
    IBookRepository repository,
    IStockAlertRepository? stockAlertRepository = null,
    IMessageBus? messageBus = null,
    TimeProvider? timeProvider = null,
    ILogger<ReleaseStockCommandHandler>? logger = null,
    IDbContextOutbox? outbox = null,
    CatalogDbContext? dbContext = null
)
{
    [WolverineHandler]
    [Deduplicated]
    public async Task Handle(ReleaseStockCommand command, CancellationToken cancellationToken)
    {
        var items = OrderLineItemSerializer
            .Deserialize(command.ItemsJson)
            .GroupBy(item => item.BookId)
            .Select(group => (BookId: group.Key, Quantity: group.Sum(item => item.Quantity)))
            .OrderBy(item => item.BookId)
            .ToList();

        if (items.Count == 0)
        {
            return;
        }

        var releasedCount = 0;
        var publisher = messageBus;

        if (outbox is not null && dbContext is not null)
        {
            outbox.Enroll(dbContext);
            publisher = outbox;
        }

        var bookIds = items.Where(item => item.Quantity > 0).Select(item => item.BookId).ToArray();
        var booksById =
            bookIds.Length == 0
                ? new Dictionary<Guid, Book>()
                : await repository.GetByIdsForUpdateAsync(bookIds, cancellationToken);

        foreach (var (bookId, quantity) in items)
        {
            if (quantity <= 0)
            {
                logger?.LogWarning(
                    "Skipping stock release for order {OrderId} book {BookId} due to non-positive quantity {Quantity}",
                    command.OrderId,
                    bookId,
                    quantity
                );
                continue;
            }

            if (!booksById.TryGetValue(bookId, out var book))
            {
                logger?.LogWarning(
                    "Skipping stock release for order {OrderId}: book {BookId} was not found",
                    command.OrderId,
                    bookId
                );
                continue;
            }

            var previousStatus = book.Status;
            book.ReleaseStock(quantity);
            releasedCount++;

            if (previousStatus == Status.OutOfStock && book.Status == Status.InStock)
            {
                await StockAlertPublisher.PublishRestockedAsync(
                    book,
                    stockAlertRepository,
                    publisher,
                    timeProvider,
                    cancellationToken
                );
            }
        }

        if (releasedCount > 0)
        {
            await repository.UnitOfWork.SaveEntitiesAsync(cancellationToken);

            logger?.LogInformation(
                "Released reserved stock for {BookCount} book(s) for order {OrderId}",
                releasedCount,
                command.OrderId
            );
        }
    }
}
