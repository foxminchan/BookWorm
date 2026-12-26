using BookWorm.Catalog.Domain.AggregatesModel.BookAggregate.Specifications;
using BookWorm.Catalog.Extensions;
using BookWorm.Chassis.AI.Search;
using BookWorm.Chassis.Data.Mapper;
using BookWorm.Chassis.Utilities.Guards;
using ZiggyCreatures.Caching.Fusion;

namespace BookWorm.Catalog.Features.Books.Similar;

internal sealed record GetSimilarBooksQuery(
    BookId Id,
    int Limit = GetSimilarBooksQuery.DefaultLimit
) : IQuery<IReadOnlyList<BookDto>>
{
    public const int DefaultLimit = 4;
    public const int MaxLimit = 20;
}

internal sealed class GetSimilarBooksHandler(
    ISearch search,
    IBookRepository repository,
    IFusionCache cache,
    IAsyncMapper<CachedBook, BookDto> mapper
) : IQueryHandler<GetSimilarBooksQuery, IReadOnlyList<BookDto>>
{
    public async ValueTask<IReadOnlyList<BookDto>> Handle(
        GetSimilarBooksQuery request,
        CancellationToken cancellationToken
    )
    {
        var sourceBook = await cache.GetOrSetAsync(
            CatalogCacheKeys.BookDetail(request.Id),
            async ctx =>
            {
                var book = await repository.GetByIdAsync((Guid)request.Id, ctx);

                Guard.Against.NotFound(book, (Guid)request.Id);

                return CachedBook.FromBook(book);
            },
            tags: [CatalogCacheKeys.BookTag],
            token: cancellationToken
        );

        var similarBooks = await cache.GetOrSetAsync<IReadOnlyList<CachedBook>>(
            CatalogCacheKeys.BookSimilar(request.Id, request.Limit),
            async ct =>
            {
                var queryText = sourceBook.BuildSearchText();
                var keywords = sourceBook.BuildKeywords();

                if (string.IsNullOrWhiteSpace(queryText))
                {
                    return [];
                }

                var snippets = await search.SearchAsync(queryText, keywords, request.Limit + 1, ct);

                var sourceId = (Guid)request.Id;
                var similarIds = snippets
                    .Select(x => x.Id)
                    .Where(id => id != sourceId)
                    .Distinct()
                    .Take(request.Limit)
                    .ToArray();

                if (similarIds.Length == 0)
                {
                    return [];
                }

                var rankById = similarIds
                    .Select((id, index) => (id, index))
                    .ToDictionary(x => x.id, x => x.index);

                var books = await repository.ListAsync(
                    new BookFilterSpec(similarIds, includeDetails: true),
                    ct
                );

                return
                [
                    .. books
                        .OrderBy(book => rankById.GetValueOrDefault((Guid)book.Id, int.MaxValue))
                        .Select(CachedBook.FromBook),
                ];
            },
            new FusionCacheEntryOptions
            {
                Duration = TimeSpan.FromMinutes(5),
                DistributedCacheDuration = TimeSpan.FromMinutes(5),
            },
            [CatalogCacheKeys.BookTag, CatalogCacheKeys.BookSearchTag],
            cancellationToken
        );

        if (similarBooks.Count == 0)
        {
            return [];
        }

        return await mapper.MapAsync(similarBooks, cancellationToken);
    }
}
