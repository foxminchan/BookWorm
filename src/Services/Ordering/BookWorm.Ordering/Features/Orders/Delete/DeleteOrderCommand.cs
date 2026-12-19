using BookWorm.Chassis.CQRS;

namespace BookWorm.Ordering.Features.Orders.Delete;

[Transactional]
internal sealed record DeleteOrderCommand(OrderId Id) : ICommand;

internal sealed class DeleteOrderHandler(IOrderRepository repository)
    : ICommandHandler<DeleteOrderCommand>
{
    public async ValueTask<Unit> Handle(
        DeleteOrderCommand request,
        CancellationToken cancellationToken
    )
    {
        var deleted = await repository.SoftDeleteAsync((Guid)request.Id, cancellationToken);

        if (!deleted)
        {
            throw new NotFoundException($"Order with id {(Guid)request.Id} not found.");
        }

        return Unit.Value;
    }
}
