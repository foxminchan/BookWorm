using BookWorm.Contracts;
using BookWorm.Ordering.Features.Orders.Create;
using Microsoft.Extensions.Caching.Distributed;
using Wolverine.Attributes;

namespace BookWorm.Ordering.IntegrationEvents.EventHandlers;

internal sealed partial class DeleteBasketCompleteCommandHandler(
    ILogger<DeleteBasketCompleteCommandHandler> logger,
    IOrderRepository? repository = null,
    IDistributedCache? distributedCache = null
)
{
    [WolverineHandler]
    public async Task Handle(
        DeleteBasketCompleteCommand message,
        CancellationToken cancellationToken
    )
    {
        LogBasketDeletionCompleted(logger, message.OrderId, message.TotalMoney);

        if (repository is not null && distributedCache is not null)
        {
            var order = await repository.GetByIdAsync(message.OrderId, cancellationToken);
            if (order is not null)
            {
                await distributedCache.RemoveAsync(
                    CreateOrderHandler.PendingCheckoutKey(order.BuyerId.ToString()),
                    CancellationToken.None
                );
            }
        }
    }

    [LoggerMessage(
        EventId = 0,
        EventName = nameof(LogBasketDeletionCompleted),
        Level = LogLevel.Information,
        Message = "Basket deletion completed for Order {OrderId}, Amount: {TotalMoney}"
    )]
    private static partial void LogBasketDeletionCompleted(
        ILogger logger,
        [SensitiveData] Guid orderId,
        decimal totalMoney
    );
}
