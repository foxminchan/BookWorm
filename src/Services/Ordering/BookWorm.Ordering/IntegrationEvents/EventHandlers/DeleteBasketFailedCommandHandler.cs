using BookWorm.Contracts;
using Wolverine.Attributes;

namespace BookWorm.Ordering.IntegrationEvents.EventHandlers;

public sealed class DeleteBasketFailedCommandHandler(IOrderRepository repository)
{
    [WolverineHandler]
    public async Task Handle(DeleteBasketFailedCommand message, CancellationToken cancellationToken)
    {
        await repository.SoftDeleteAsync(message.OrderId, cancellationToken);
    }
}
