using BookWorm.Catalog.Domain.AggregatesModel.BookAggregate.Specifications;
using BookWorm.Catalog.Features.Authors.List;
using BookWorm.Catalog.Features.Books;
using BookWorm.Catalog.Features.Books.Get;
using BookWorm.Catalog.Features.Books.List;
using BookWorm.Catalog.Features.Categories.List;
using BookWorm.Catalog.Features.Dashboard;
using Grpc.Core;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.RateLimiting;
using ZiggyCreatures.Caching.Fusion;
using Status = BookWorm.Catalog.Domain.AggregatesModel.BookAggregate.Status;

namespace BookWorm.Catalog.Grpc.Services;

[EnableRateLimiting(RateLimiterExtensions.PerUserPolicy)]
internal sealed class BookService(
    IBookRepository repository,
    ILogger<BookService> logger,
    ISender sender,
    IFusionCache cache
) : BookGrpcService.BookGrpcServiceBase
{
    internal const int MaxBookIdsPerRequest = 100;

    [Authorize(Policy = Authorization.Policies.Admin)]
    public override async Task<GetDashboardResponse> GetDashboard(
        GetDashboardRequest request,
        ServerCallContext context
    )
    {
        var summary = await sender.Send(new GetCatalogDashboardQuery(), context.CancellationToken);
        return new()
        {
            TotalBooks = summary.TotalBooks,
            Categories =
            {
                summary.Categories.Select(category => new DashboardCategory
                {
                    Name = category.Name,
                    Value = category.Value,
                }),
            },
        };
    }

    [AllowAnonymous]
    public override async Task<GetBookResponse> GetBook(
        GetBookRequest request,
        ServerCallContext context
    )
    {
        if (logger.IsEnabled(LogLevel.Debug))
        {
            logger.LogDebug(
                "[{Service}] - Getting book status with id: {Id}",
                nameof(BookService),
                request.BookId
            );
        }

        var bookId = ParseBookId(request.BookId);
        var book = await cache.GetOrSetAsync(
            CatalogCacheKeys.BookSummary(bookId),
            async ct =>
                await repository.GetSummaryByIdAsync(bookId, ct)
                ?? throw new RpcException(
                    new(StatusCode.NotFound, $"Book with id {request.BookId} not found.")
                ),
            tags: [CatalogCacheKeys.BookTag],
            token: context.CancellationToken
        );

        return MapToBookResponse(book);
    }

    [AllowAnonymous]
    public override async Task<GetBooksResponse> GetBooks(
        GetBooksRequest request,
        ServerCallContext context
    )
    {
        if (logger.IsEnabled(LogLevel.Debug))
        {
            logger.LogDebug(
                "[{Service}] - Getting book status with id: {Id}",
                nameof(BookService),
                request.BookIds
            );
        }

        if (request.BookIds.Count > MaxBookIdsPerRequest)
        {
            throw new RpcException(
                new(
                    StatusCode.InvalidArgument,
                    $"Cannot request more than {MaxBookIdsPerRequest} books at once."
                )
            );
        }

        var bookIds = request.BookIds.Select(ParseBookId).Distinct().ToArray();

        if (bookIds.Length == 0)
        {
            return new();
        }

        Dictionary<Guid, BookSummary> summaries = [with(bookIds.Length)];
        var missingIds = await GetCachedSummariesAsync(
            bookIds,
            summaries,
            context.CancellationToken
        );

        await FetchAndCacheMissingSummariesAsync(missingIds, summaries, context.CancellationToken);

        var ordered = bookIds.Where(summaries.ContainsKey).Select(id => summaries[id]).ToArray();

        return MapToBookResponse(ordered);
    }

    private async Task<List<Guid>> GetCachedSummariesAsync(
        Guid[] bookIds,
        Dictionary<Guid, BookSummary> summaries,
        CancellationToken cancellationToken
    )
    {
        List<Guid> missingIds = [];
        List<(Guid BookId, Task<MaybeValue<BookSummary>> Task)>? pendingLookups = null;

        foreach (var bookId in bookIds)
        {
            var lookupTask = cache.TryGetAsync<BookSummary>(
                CatalogCacheKeys.BookSummary(bookId),
                token: cancellationToken
            );

            if (lookupTask.IsCompletedSuccessfully)
            {
                RecordCacheLookup(bookId, lookupTask.Result, summaries, missingIds);
            }
            else
            {
                (pendingLookups ??= []).Add((bookId, lookupTask.AsTask()));
            }
        }

        if (pendingLookups is not null)
        {
            await Task.WhenAll(pendingLookups.Select(static p => p.Task));

            foreach (var (bookId, pendingTask) in pendingLookups)
            {
                RecordCacheLookup(bookId, await pendingTask, summaries, missingIds);
            }
        }

        return missingIds;
    }

    private static void RecordCacheLookup(
        Guid bookId,
        MaybeValue<BookSummary> cached,
        Dictionary<Guid, BookSummary> summaries,
        List<Guid> missingIds
    )
    {
        if (cached is { HasValue: true, Value: not null })
        {
            summaries[bookId] = cached.Value;
        }
        else
        {
            missingIds.Add(bookId);
        }
    }

    private async Task FetchAndCacheMissingSummariesAsync(
        List<Guid> missingIds,
        Dictionary<Guid, BookSummary> summaries,
        CancellationToken cancellationToken
    )
    {
        if (missingIds.Count == 0)
        {
            return;
        }

        var fetched = await repository.ListSummariesAsync(
            new BookFilterSpec([.. missingIds]),
            cancellationToken
        );

        List<Task>? pendingWrites = null;
        foreach (var summary in fetched)
        {
            summaries[(Guid)summary.Id] = summary;
            var writeTask = cache.SetAsync(
                CatalogCacheKeys.BookSummary(summary.Id),
                summary,
                tags: [CatalogCacheKeys.BookTag],
                token: cancellationToken
            );

            if (writeTask.IsCompletedSuccessfully)
            {
                writeTask.GetAwaiter().GetResult();
            }
            else
            {
                (pendingWrites ??= []).Add(writeTask.AsTask());
            }
        }

        if (pendingWrites is not null)
        {
            await Task.WhenAll(pendingWrites);
        }
    }

    [AllowAnonymous]
    public override async Task<ListBooksResponse> ListBooks(
        ListBooksRequest request,
        ServerCallContext context
    )
    {
        var search = string.IsNullOrWhiteSpace(request.Search) ? null : request.Search;
        var result = await sender.Send(
            new ListBooksQuery(Search: search),
            context.CancellationToken
        );

        return new() { Books = { result.Select(MapToBookItem) } };
    }

    [AllowAnonymous]
    public override async Task<GetBookDetailsResponse> GetBookDetails(
        GetBookDetailsRequest request,
        ServerCallContext context
    )
    {
        var bookId = ParseBookId(request.BookId);

        try
        {
            var book = await sender.Send(
                new GetBookQuery(BookId.From(bookId)),
                context.CancellationToken
            );

            return new() { Book = MapToBookItem(book) };
        }
        catch (NotFoundException)
        {
            throw new RpcException(
                new(StatusCode.NotFound, $"Book with id {request.BookId} not found.")
            );
        }
    }

    [AllowAnonymous]
    public override async Task<ListCategoriesResponse> ListCategories(
        ListCategoriesRequest request,
        ServerCallContext context
    )
    {
        var categories = await sender.Send(new ListCategoriesQuery(), context.CancellationToken);

        return new()
        {
            Categories =
            {
                categories.Select(c => new CategoryItem
                {
                    Id = c.Id.ToString(),
                    Name = c.Name ?? string.Empty,
                }),
            },
        };
    }

    [AllowAnonymous]
    public override async Task<ListAuthorsResponse> ListAuthors(
        ListAuthorsRequest request,
        ServerCallContext context
    )
    {
        var authors = await sender.Send(new ListAuthorsQuery(), context.CancellationToken);

        return new()
        {
            Authors =
            {
                authors.Select(a => new AuthorItem
                {
                    Id = a.Id.ToString(),
                    Name = a.Name ?? string.Empty,
                }),
            },
        };
    }

    private static Guid ParseBookId(string rawBookId)
    {
        if (!Guid.TryParse(rawBookId, out var bookId))
        {
            throw new RpcException(
                new(StatusCode.InvalidArgument, $"Invalid book id '{rawBookId}'.")
            );
        }

        return bookId;
    }

    private static BookItem MapToBookItem(BookDto book)
    {
        return new()
        {
            Id = book.Id.ToString(),
            Name = book.Name ?? string.Empty,
            Description = book.Description ?? string.Empty,
            ImageUrl = book.ImageUrl ?? string.Empty,
            Price = book.Price,
            PriceSale = book.PriceSale,
            Status = book.Status == Status.InStock ? BookStatus.InStock : BookStatus.OutOfStock,
            AverageRating = book.AverageRating,
            TotalReviews = book.TotalReviews,
            Category = book.Category is null
                ? null
                : new()
                {
                    Id = book.Category.Id.ToString(),
                    Name = book.Category.Name ?? string.Empty,
                },
            Publisher = book.Publisher is null
                ? null
                : new()
                {
                    Id = book.Publisher.Id.ToString(),
                    Name = book.Publisher.Name ?? string.Empty,
                },
            Authors =
            {
                book.Authors.Select(a => new AuthorItem
                {
                    Id = a.Id.ToString(),
                    Name = a.Name ?? string.Empty,
                }),
            },
        };
    }

    private static GetBookResponse MapToBookResponse(BookSummary book)
    {
        return new()
        {
            Id = book.Id.ToString(),
            Name = book.Name,
            Price = book.OriginalPrice,
            PriceSale = book.DiscountPrice,
            Status = book.Status == Status.InStock ? BookStatus.InStock : BookStatus.OutOfStock,
        };
    }

    private static GetBooksResponse MapToBookResponse(IReadOnlyList<BookSummary> books)
    {
        return new() { Books = { books.Select(MapToBookResponse) } };
    }
}
