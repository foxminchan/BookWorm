using BookWorm.Catalog.Domain.AggregatesModel.StockAlertAggregate.Specifications;
using BookWorm.Contracts;
using Wolverine;

namespace BookWorm.Catalog.Features.Books.StockAlerts;

internal static class StockAlertPublisher
{
    public static async Task PublishRestockedAsync(
        Book book,
        IStockAlertRepository? stockAlertRepository,
        IMessageBus? messageBus,
        TimeProvider? timeProvider,
        CancellationToken cancellationToken
    )
    {
        if (stockAlertRepository is null || messageBus is null)
        {
            return;
        }

        var pendingAlerts = await stockAlertRepository.ListAsync(
            new StockAlertFilterSpec(book.Id),
            cancellationToken
        );

        if (pendingAlerts.Count == 0)
        {
            return;
        }

        var now = (timeProvider ?? TimeProvider.System).GetUtcNow().UtcDateTime;

        foreach (var alert in pendingAlerts)
        {
            cancellationToken.ThrowIfCancellationRequested();

            await messageBus.PublishAsync(
                new BookRestockedIntegrationEvent(
                    (Guid)book.Id,
                    book.Name ?? string.Empty,
                    book.StockQuantity,
                    alert.FullName,
                    alert.Email
                )
            );

            alert.MarkNotified(now);
        }
    }
}
