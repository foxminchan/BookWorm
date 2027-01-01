using System.Net;
using BookWorm.Contracts;
using Microsoft.Azure.Cosmos;
using Wolverine.Attributes;

namespace BookWorm.Rating.IntegrationEvents.EventHandlers;

public sealed class OrderStatusChangedToCompleteIntegrationEventHandler(
    IVerifiedPurchaseRepository repository,
    ILogger<OrderStatusChangedToCompleteIntegrationEventHandler> logger
)
{
    [WolverineHandler]
    public async Task Handle(
        OrderStatusChangedToCompleteIntegrationEvent @event,
        CancellationToken cancellationToken
    )
    {
        if (@event.BasketId == Guid.Empty || string.IsNullOrWhiteSpace(@event.ItemsJson))
        {
            return;
        }

        var items = OrderLineItemSerializer.Deserialize(@event.ItemsJson);
        if (items.Count == 0)
        {
            return;
        }

        var userId = UserId.From(@event.BasketId);
        var addedCount = 0;

        foreach (var bookGuid in items.Select(item => item.BookId).Distinct())
        {
            var bookId = BookId.From(bookGuid);
            if (await repository.ExistsAsync(bookId, userId, cancellationToken))
            {
                continue;
            }

            await repository.AddAsync(
                new(bookId, userId, OrderId.From(@event.OrderId), @event.CreationDate),
                cancellationToken
            );
            addedCount++;
        }

        if (addedCount == 0)
        {
            return;
        }

        try
        {
            await repository.UnitOfWork.SaveEntitiesAsync(cancellationToken);
        }
        catch (DbUpdateException ex)
            when (ex.InnerException is CosmosException { StatusCode: HttpStatusCode.Conflict })
        {
            if (logger.IsEnabled(LogLevel.Debug))
            {
                logger.LogDebug(
                    ex,
                    "Verified purchase already recorded for order {OrderId} and user {UserId}",
                    @event.OrderId,
                    @event.BasketId
                );
            }

            return;
        }

        logger.LogInformation(
            "Recorded {Count} verified purchase(s) for order {OrderId} and user {UserId}",
            addedCount,
            @event.OrderId,
            @event.BasketId
        );
    }
}
