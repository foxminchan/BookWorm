using BookWorm.Chassis.CQRS;

namespace BookWorm.Catalog.Features.Books.Create;

[Transactional]
internal sealed class CreateBookCommand : ICommand<BookId>, IBookInput
{
    [JsonIgnore]
    public string? ImageName { get; set; }

    public string Name { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public IFormFile? Image { get; init; }
    public decimal Price { get; init; }
    public decimal? PriceSale { get; init; }
    public Guid CategoryId { get; init; }
    public Guid PublisherId { get; init; }
    public Guid[] AuthorIds { get; init; } = [];
}

internal sealed class CreateBookHandler(
    IBookRepository repository,
    IBlobService? blobService = null,
    ILogger<CreateBookHandler>? logger = null
) : ICommandHandler<CreateBookCommand, BookId>
{
    public async ValueTask<BookId> Handle(
        CreateBookCommand request,
        CancellationToken cancellationToken
    )
    {
        try
        {
            var book = new Book(
                request.Name,
                request.Description,
                request.ImageName,
                request.Price,
                request.PriceSale,
                CategoryId.From(request.CategoryId),
                PublisherId.From(request.PublisherId),
                [.. request.AuthorIds.Select(AuthorId.From)]
            );

            var result = await repository.AddAsync(book, cancellationToken);

            await repository.UnitOfWork.SaveEntitiesAsync(cancellationToken);

            return result.Id;
        }
        catch
        {
            if (request.ImageName is not null && blobService is not null)
            {
                try
                {
                    await blobService.DeleteFileAsync(request.ImageName, CancellationToken.None);
                }
                catch (Exception cleanupEx)
                {
                    logger?.LogError(
                        cleanupEx,
                        "Failed to delete orphaned book image {ImageName} after create failure",
                        request.ImageName
                    );
                }
            }

            throw;
        }
    }
}
