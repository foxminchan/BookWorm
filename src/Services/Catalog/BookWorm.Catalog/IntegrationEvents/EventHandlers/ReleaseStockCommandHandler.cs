using BookWorm.Catalog.Features.Books.StockAlerts;
using BookWorm.Contracts;
using Wolverine;
using Wolverine.Attributes;

namespace BookWorm.Catalog.IntegrationEvents.EventHandlers;

public sealed class ReleaseStockCommandHandler(
    IBookRepository repository,
    IStockAlertRepository? stockAlertRepository = null,
    IMessageBus? messageBus = null,
    TimeProvider? timeProvider = null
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

        var updated = false;

        foreach (var (bookId, quantity) in items)
        {
            if (quantity <= 0)
            {
                continue;
            }

            var book = await repository.GetByIdForUpdateAsync(
                bookId,
                cancellationToken: cancellationToken
            );

            if (book is null)
            {
                continue;
            }

            var previousStatus = book.Status;
            book.ReleaseStock(quantity);
            updated = true;

            if (previousStatus == Status.OutOfStock && book.Status == Status.InStock)
            {
                await StockAlertPublisher.PublishRestockedAsync(
                    book,
                    stockAlertRepository,
                    messageBus,
                    timeProvider,
                    cancellationToken
                );
            }
        }

        if (updated)
        {
            await repository.UnitOfWork.SaveEntitiesAsync(cancellationToken);
        }
    }
}
