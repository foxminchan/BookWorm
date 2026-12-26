using BookWorm.Chassis.Data.Mapper;

namespace BookWorm.Catalog.Features.Books;

[ExcludeFromCodeCoverage]
internal sealed class DomainToDtoMapper(IBlobService blobService)
    : IAsyncMapper<Book, BookDto>,
        IAsyncMapper<CachedBook, BookDto>
{
    public ValueTask<BookDto> MapAsync(Book book, CancellationToken cancellationToken = default)
    {
        return MapAsync(CachedBook.FromBook(book), cancellationToken);
    }

    public async ValueTask<IReadOnlyList<BookDto>> MapAsync(
        IReadOnlyList<Book> models,
        CancellationToken cancellationToken = default
    )
    {
        if (models.Count == 0)
        {
            return [];
        }

        List<BookDto> results = [with(models.Count)];
        foreach (var model in models)
        {
            results.Add(await MapAsync(model, cancellationToken));
        }

        return results;
    }

    public async ValueTask<BookDto> MapAsync(
        CachedBook book,
        CancellationToken cancellationToken = default
    )
    {
        var imageUrl = book.Image is not null
            ? await blobService.GetFileSasUrlAsync(book.Image, cancellationToken)
            : null;

        return new(
            book.Id,
            book.Name,
            book.Description,
            imageUrl,
            book.Price,
            book.PriceSale,
            book.Status,
            book.Category,
            book.Publisher,
            book.Authors,
            book.AverageRating,
            book.TotalReviews,
            book.Version,
            book.StockQuantity
        );
    }

    public async ValueTask<IReadOnlyList<BookDto>> MapAsync(
        IReadOnlyList<CachedBook> models,
        CancellationToken cancellationToken = default
    )
    {
        if (models.Count == 0)
        {
            return [];
        }

        List<BookDto> results = [with(models.Count)];
        foreach (var model in models)
        {
            results.Add(await MapAsync(model, cancellationToken));
        }

        return results;
    }
}
