using BookWorm.Chassis.EventBus.Idempotency;
using BookWorm.Contracts;
using Wolverine.Attributes;

namespace BookWorm.Ordering.IntegrationEvents.EventHandlers;

internal sealed class DeleteBasketFailedCommandHandler(
    IOrderRepository repository,
    IIntegrationEventIdempotencyGuard? idempotencyGuard = null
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
                await repository.SoftDeleteAsync(message.OrderId, ct);
            },
            cancellationToken: cancellationToken
        );
    }
}
