using BookWorm.Catalog.Domain.AggregatesModel.BookAggregate.Specifications;

namespace BookWorm.Catalog.Features.Publishers.Delete;

internal sealed class DeletePublisherValidator : AbstractValidator<DeletePublisherCommand>
{
    public DeletePublisherValidator(IBookRepository repository)
    {
        RuleFor(x => x.Id)
            .MustAsync(
                async (publisherId, cancellationToken) =>
                    !await repository.AnyAsync(
                        new BookFilterSpec(null, [publisherId]),
                        cancellationToken
                    )
            )
            .WithMessage("Publisher has books and cannot be deleted");
    }
}
