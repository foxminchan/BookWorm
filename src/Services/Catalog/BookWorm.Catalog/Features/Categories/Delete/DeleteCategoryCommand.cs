using BookWorm.Chassis.Utilities.Guards;

namespace BookWorm.Catalog.Features.Categories.Delete;

internal sealed record DeleteCategoryCommand(Guid Id) : ICommand;

internal sealed class DeleteCategoryHandler(ICategoryRepository repository)
    : ICommandHandler<DeleteCategoryCommand>
{
    public async ValueTask<Unit> Handle(
        DeleteCategoryCommand request,
        CancellationToken cancellationToken
    )
    {
        var category = await repository.GetByIdAsync(request.Id, cancellationToken);

        Guard.Against.NotFound(category, request.Id);

        category.Remove();

        repository.Delete(category);

        await repository.UnitOfWork.SaveEntitiesAsync(cancellationToken);

        return Unit.Value;
    }
}
