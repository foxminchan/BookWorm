using BookWorm.Chassis.CQRS;
using BookWorm.Chassis.Utilities.Guards;

namespace BookWorm.Catalog.Features.Books.Update;

[Transactional]
public sealed class UpdateBookCommand : ICommand, IHasExpectedVersion, IBookInput
{
    public Guid Id { get; init; }
    public bool IsRemoveImage { get; init; }

    [JsonIgnore]
    public string? ImageUrn { get; set; }

    public string Name { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public IFormFile? Image { get; init; }
    public decimal Price { get; init; }
    public decimal? PriceSale { get; init; }
    public Guid CategoryId { get; init; }
    public Guid PublisherId { get; init; }
    public Guid[] AuthorIds { get; init; } = [];

    [JsonIgnore]
    public uint? ExpectedVersion { get; set; }
}

internal sealed class UpdateBookHandler(IBookRepository repository)
    : ICommandHandler<UpdateBookCommand>
{
    public async ValueTask<Unit> Handle(
        UpdateBookCommand request,
        CancellationToken cancellationToken
    )
    {
        var book = await repository.GetByIdAsync(request.Id, cancellationToken);

        Guard.Against.NotFound(book, request.Id);

        if (request.ExpectedVersion is { } expectedVersion && book.RowVersion != expectedVersion)
        {
            throw new DbUpdateConcurrencyException(
                $"Book '{request.Id}' was modified by another request (expected version {expectedVersion}, actual {book.RowVersion})."
            );
        }

        var existingImage = book.Image;
        var imageName = request.IsRemoveImage ? null : request.ImageUrn ?? existingImage;

        book.Update(
            request.Name,
            request.Description,
            request.Price,
            request.PriceSale,
            imageName,
            CategoryId.From(request.CategoryId),
            PublisherId.From(request.PublisherId),
            [.. request.AuthorIds.Select(AuthorId.From)]
        );

        await repository.UnitOfWork.SaveEntitiesAsync(cancellationToken);

        if (request.IsRemoveImage)
        {
            request.ImageUrn = existingImage;
        }

        return Unit.Value;
    }
}
