using System.Globalization;
using BookWorm.Catalog.Domain.AggregatesModel.BookAggregate.Specifications;
using BookWorm.Chassis.AI.Search;
using BookWorm.Chassis.Data.Mapper;
using BookWorm.SharedKernel.Results;
using ZiggyCreatures.Caching.Fusion;

namespace BookWorm.Catalog.Features.Books.List;

internal sealed record ListBooksQuery : BookFilterParameters, IQuery<PagedResult<BookDto>>
{
    public ListBooksQuery(
        int PageIndex = Pagination.DefaultPageIndex,
        int PageSize = Pagination.DefaultPageSize,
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
        )
    {
        this.PageIndex = PageIndex;
        this.PageSize = PageSize;
    }

    [Description("Number of items to return in a single page of results")]
    [DefaultValue(Pagination.DefaultPageIndex)]
    public int PageIndex { get; init; } = Pagination.DefaultPageIndex;

    [Description("Number of items to return in a single page of results")]
    [DefaultValue(Pagination.DefaultPageSize)]
    public int PageSize { get; init; } = Pagination.DefaultPageSize;
}

internal sealed class ListBooksHandler(
    ISearch search,
    IBookRepository repository,
    IFusionCache cache,
    IAsyncMapper<CachedBook, BookDto> mapper
) : IQueryHandler<ListBooksQuery, PagedResult<BookDto>>
{
    public async ValueTask<PagedResult<BookDto>> Handle(
        ListBooksQuery request,
        CancellationToken cancellationToken
    )
    {
        Guid[] ids = [];
        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var normalizedSearch = request.Search.Trim().ToLowerInvariant();
            var topK = Math.Clamp(request.PageIndex * request.PageSize, 1, 200);

            ids = await cache.GetOrSetAsync(
                CatalogCacheKeys.BookSearch(normalizedSearch, topK),
                async ct =>
                {
                    var response = await search.SearchAsync(
                        request.Search,
                        [nameof(Book), request.Search],
                        topK,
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
                return [with([], request.PageIndex, request.PageSize, 0)];
            }
        }

        var canonicalKey = BuildListCacheKey(request, ids);

        var page = await cache.GetOrSetAsync(
            CatalogCacheKeys.BookList(canonicalKey),
            async ct =>
            {
                var filterSpec = new BookFilterSpec(
                    request.PageIndex,
                    request.PageSize,
                    request.OrderBy,
                    request.IsDescending,
                    request.MinPrice,
                    request.MaxPrice,
                    request.CategoryId,
                    request.PublisherId,
                    request.AuthorIds,
                    ids
                );

                var books = await repository.ListAsync(filterSpec, ct);

                long totalItems;
                if (ids.Length > 0 && ids.Length < request.PageSize && request.PageIndex == 1)
                {
                    totalItems = books.Count;
                }
                else
                {
                    var countSpec = new BookFilterSpec(
                        request.MinPrice,
                        request.MaxPrice,
                        request.CategoryId,
                        request.PublisherId,
                        request.AuthorIds,
                        ids
                    );

                    totalItems = await repository.CountAsync(countSpec, ct);
                }

                return new CachedBookPage([.. books.Select(CachedBook.FromBook)], totalItems);
            },
            options => options.SetDuration(TimeSpan.FromSeconds(60)),
            [CatalogCacheKeys.BookListTag],
            cancellationToken
        );

        var results = await mapper.MapAsync(page.Items, cancellationToken);

        return [with(results, request.PageIndex, request.PageSize, page.TotalItems)];
    }

    private static string BuildListCacheKey(ListBooksQuery request, Guid[] searchIds)
    {
        var orderBy = string.IsNullOrWhiteSpace(request.OrderBy)
            ? string.Empty
            : request.OrderBy.Trim().ToLowerInvariant();

        var categoryIds = FormatGuids(request.CategoryId);
        var publisherIds = FormatGuids(request.PublisherId);
        var authorIds = FormatGuids(request.AuthorIds);
        var formattedSearchIds = FormatGuids(searchIds);

        return string.Create(
            CultureInfo.InvariantCulture,
            $"p={request.PageIndex}|s={request.PageSize}|o={orderBy}|d={request.IsDescending}|min={request.MinPrice}|max={request.MaxPrice}|c={categoryIds}|pub={publisherIds}|a={authorIds}|ids={formattedSearchIds}"
        );
    }

    private static string FormatGuids(Guid[]? guids)
    {
        if (guids is null or { Length: 0 })
        {
            return string.Empty;
        }

        return string.Join(",", guids.OrderBy(id => id).Select(id => id.ToString("N")));
    }
}
