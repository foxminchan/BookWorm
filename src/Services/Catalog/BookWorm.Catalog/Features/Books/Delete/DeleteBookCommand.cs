using BookWorm.Chassis.CQRS;
using BookWorm.Chassis.Utilities.Guards;

namespace BookWorm.Catalog.Features.Books.Delete;

[Transactional]
internal sealed record DeleteBookCommand(Guid Id) : ICommand;

internal sealed class DeleteBookHandler(IBookRepository repository)
    : ICommandHandler<DeleteBookCommand>
{
    public async ValueTask<Unit> Handle(
        DeleteBookCommand request,
        CancellationToken cancellationToken
    )
    {
        var book = await repository.GetByIdForUpdateAsync(
            request.Id,
            cancellationToken: cancellationToken
        );

        Guard.Against.NotFound(book, request.Id);

        book.Delete();

        await repository.UnitOfWork.SaveEntitiesAsync(cancellationToken);

        return Unit.Value;
    }
}
