using BookWorm.Chassis.EventBus.Idempotency;
using BookWorm.Contracts;
using BookWorm.Ordering.Features.Orders.Create;
using Microsoft.Extensions.Caching.Distributed;
using Wolverine.Attributes;

namespace BookWorm.Ordering.IntegrationEvents.EventHandlers;

internal sealed class DeleteBasketFailedCommandHandler(
    IOrderRepository repository,
    IIntegrationEventIdempotencyGuard? idempotencyGuard = null,
    IDistributedCache? distributedCache = null
)
{
    [WolverineHandler]
    public async Task Handle(DeleteBasketFailedCommand message, CancellationToken cancellationToken)
    {
        await idempotencyGuard.ExecuteAsync(
            message.Id,
            nameof(DeleteBasketFailedCommandHandler),
            async ct =>
            {
                var order = await repository.GetByIdAsync(message.OrderId, ct);

                if (order is not null)
                {
                    order.Delete();

                    await repository.UnitOfWork.SaveEntitiesAsync(ct);
                }

                if (distributedCache is not null)
                {
                    await distributedCache.RemoveAsync(
                        CreateOrderHandler.PendingCheckoutKey(message.BasketId.ToString()),
                        CancellationToken.None
                    );
                }
            },
            cancellationToken: cancellationToken
        );
    }
}
