using System.Runtime.CompilerServices;
using BookWorm.Catalog.Domain.AggregatesModel.BookAggregate.Specifications;
using BookWorm.Chassis.AI.Search;
using ZiggyCreatures.Caching.Fusion;

namespace BookWorm.Catalog.Features.Books.Export;

internal sealed record ExportBooksQuery(
    [property: Description("Property to order results by")]
    [property: DefaultValue(nameof(Book.Name))]
        string? OrderBy = nameof(Book.Name),
    [property: Description("Whether to order results in descending order")]
    [property: DefaultValue(false)]
        bool IsDescending = false,
    [property: Description("Search term to filter results by")]
    [property: DefaultValue(null)]
        string? Search = null,
    [property: Description("Minimum price to filter results by")]
    [property: DefaultValue(null)]
        decimal? MinPrice = null,
    [property: Description("Maximum price to filter results by")]
    [property: DefaultValue(null)]
        decimal? MaxPrice = null,
    [property: Description("Category IDs to filter results by")]
    [property: DefaultValue(null)]
        Guid[]? CategoryId = null,
    [property: Description("Publisher IDs to filter results by")]
    [property: DefaultValue(null)]
        Guid[]? PublisherId = null,
    [property: Description("Author IDs to filter results by")]
    [property: DefaultValue(null)]
        Guid[]? AuthorIds = null
) : IStreamQuery<BookExportRow>;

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
