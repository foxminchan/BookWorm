using BookWorm.Catalog.Domain.AggregatesModel.BookAggregate.Specifications;

namespace BookWorm.Catalog.Features.Authors.Delete;

internal sealed class DeleteAuthorValidator : AbstractValidator<DeleteAuthorCommand>
{
    public DeleteAuthorValidator(IAuthorRepository repository)
    {
        RuleFor(x => x.Id)
            .MustAsync(
                async (authorId, cancellationToken) =>
                    !await repository.AnyAsync(
                        new BookAuthorFilterSpec((Guid)authorId),
                        cancellationToken
                    )
            )
            .WithMessage("Author has books and cannot be deleted");
    }
}
