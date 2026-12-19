using BookWorm.Chassis.Utilities.Guards;

namespace BookWorm.Catalog.Features.Publishers.Delete;

internal sealed record DeletePublisherCommand(Guid Id) : ICommand;

internal sealed class DeletePublisherHandler(IPublisherRepository repository)
    : ICommandHandler<DeletePublisherCommand>
{
    public async ValueTask<Unit> Handle(
        DeletePublisherCommand request,
        CancellationToken cancellationToken
    )
    {
        var publisher = await repository.GetByIdAsync(request.Id, cancellationToken);

        Guard.Against.NotFound(publisher, request.Id);

        publisher.Remove();

        repository.Delete(publisher);

        await repository.UnitOfWork.SaveEntitiesAsync(cancellationToken);

        return Unit.Value;
    }
}
