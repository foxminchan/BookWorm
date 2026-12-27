using BookWorm.Contracts;
using Wolverine.Attributes;

namespace BookWorm.Ordering.IntegrationEvents.EventHandlers;

public sealed class DeleteBasketFailedCommandHandler(
    IOrderRepository repository,
    ILogger<DeleteBasketFailedCommandHandler>? logger = null
)
{
    [WolverineHandler]
    public async Task Handle(DeleteBasketFailedCommand message, CancellationToken cancellationToken)
    {
        logger?.LogWarning(
            "Soft-deleting order {OrderId} after basket deletion failed",
            message.OrderId
        );

        await repository.SoftDeleteAsync(message.OrderId, cancellationToken);
    }
}
