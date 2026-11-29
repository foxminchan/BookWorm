using BookWorm.Chassis.CQRS;
using BookWorm.Chassis.Utilities.Guards;
using BookWorm.Ordering.Domain.AggregatesModel.OrderAggregate.Specifications;

namespace BookWorm.Ordering.Features.Orders.Complete;

[Transactional]
public sealed record CompleteOrderCommand(Guid OrderId) : ICommand<OrderDetailDto>;

internal sealed class CompleteOrderHandler(
    IOrderRepository repository,
    ClaimsPrincipal claimsPrincipal
) : ICommandHandler<CompleteOrderCommand, OrderDetailDto>
{
    public async ValueTask<OrderDetailDto> Handle(
        CompleteOrderCommand request,
        CancellationToken cancellationToken
    )
    {
        Guard.Against.NotInRole(
            claimsPrincipal,
            Authorization.Roles.Admin,
            "Only administrators can complete orders."
        );

        var spec = new OrderFilterSpec(request.OrderId, Status.New);

        var order = await repository.FirstOrDefaultAsync(spec, cancellationToken);

        Guard.Against.NotFound(order, request.OrderId);

        order.MarkAsCompleted();

        await repository.UnitOfWork.SaveEntitiesAsync(cancellationToken);

        return order.ToOrderDetailDto();
    }
}
