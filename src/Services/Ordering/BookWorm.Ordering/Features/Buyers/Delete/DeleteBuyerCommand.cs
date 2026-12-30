using BookWorm.Chassis.CQRS;
using BookWorm.Ordering.Domain.AggregatesModel.OrderAggregate.Specifications;

namespace BookWorm.Ordering.Features.Buyers.Delete;

[Transactional]
internal sealed record DeleteBuyerCommand(BuyerId Id) : ICommand;

internal sealed class DeleteBuyerHandler(
    IBuyerRepository repository,
    IOrderRepository orderRepository
) : ICommandHandler<DeleteBuyerCommand>
{
    public async ValueTask<Unit> Handle(
        DeleteBuyerCommand request,
        CancellationToken cancellationToken
    )
    {
        var hasOrders = await orderRepository.AnyAsync(
            new OrderFilterSpec(buyerId: (Guid)request.Id, ignoreQueryFilters: true),
            cancellationToken
        );

        if (hasOrders)
        {
            throw new InvalidOperationException(
                $"Buyer with id {(Guid)request.Id} cannot be deleted because they have existing orders."
            );
        }

        var deleted = await repository.DeleteByIdAsync((Guid)request.Id, cancellationToken);

        if (!deleted)
        {
            throw new NotFoundException($"Buyer with id {(Guid)request.Id} not found.");
        }

        return Unit.Value;
    }
}
