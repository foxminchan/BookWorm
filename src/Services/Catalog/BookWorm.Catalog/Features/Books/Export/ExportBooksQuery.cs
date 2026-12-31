using System.Runtime.CompilerServices;
using BookWorm.Catalog.Domain.AggregatesModel.BookAggregate.Specifications;
using BookWorm.Chassis.AI.Search;
using ZiggyCreatures.Caching.Fusion;

namespace BookWorm.Catalog.Features.Books.Export;

internal sealed record ExportBooksQuery : BookFilterParameters, IStreamQuery<BookExportRow>
{
    public ExportBooksQuery(
        string? OrderBy = nameof(Book.Name),
        bool IsDescending = false,
        string? Search = null,
        decimal? MinPrice = null,
        decimal? MaxPrice = null,
        Guid[]? CategoryId = null,
        Guid[]? PublisherId = null,
        Guid[]? AuthorIds = null
    )
        : base(
            OrderBy,
            IsDescending,
            Search,
            MinPrice,
            MaxPrice,
            CategoryId,
            PublisherId,
            AuthorIds
        ) { }
}

internal sealed class ExportBooksHandler(
    ISearch search,
    IBookRepository repository,
    IFusionCache cache
) : IStreamQueryHandler<ExportBooksQuery, BookExportRow>
{
    private const int SearchTopK = 200;

    public async IAsyncEnumerable<BookExportRow> Handle(
        ExportBooksQuery request,
        [EnumeratorCancellation] CancellationToken cancellationToken
    )
    {
        Guid[] ids = [];
        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var normalizedSearch = request.Search.Trim().ToLowerInvariant();

            ids = await cache.GetOrSetAsync(
                CatalogCacheKeys.BookSearch(normalizedSearch, SearchTopK),
                async ct =>
                {
                    var response = await search.SearchAsync(
                        request.Search,
                        [nameof(Book), request.Search],
                        SearchTopK,
                        ct
                    );

                    return response.Select(x => x.Id).ToArray();
                },
                options => options.SetDuration(TimeSpan.FromMinutes(5)),
                [CatalogCacheKeys.BookSearchTag],
                cancellationToken
            );

            if (ids.Length == 0)
            {
                yield break;
            }
        }

        var spec = new BookFilterSpec(
            request.OrderBy,
            request.IsDescending,
            request.MinPrice,
            request.MaxPrice,
            request.CategoryId,
            request.PublisherId,
            request.AuthorIds,
            ids
        );

        await foreach (
            var row in repository.StreamExportAsync(
                spec,
                CsvResults.DefaultMaxExportRows,
                cancellationToken
            )
        )
        {
            yield return row;
        }
    }
}
