using BookWorm.Chassis.CQRS;

namespace BookWorm.Ordering.Features.Buyers.Delete;

[Transactional]
internal sealed record DeleteBuyerCommand(BuyerId Id) : ICommand;

internal sealed class DeleteBuyerHandler(IBuyerRepository repository)
    : ICommandHandler<DeleteBuyerCommand>
{
    public async ValueTask<Unit> Handle(
        DeleteBuyerCommand request,
        CancellationToken cancellationToken
    )
    {
        var deleted = await repository.DeleteByIdAsync((Guid)request.Id, cancellationToken);

        if (!deleted)
        {
            throw new NotFoundException($"Buyer with id {(Guid)request.Id} not found.");
        }

        return Unit.Value;
    }
}
