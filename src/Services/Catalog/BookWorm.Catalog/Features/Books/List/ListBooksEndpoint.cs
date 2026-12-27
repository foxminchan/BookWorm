using BookWorm.SharedKernel.Results;
using Microsoft.AspNetCore.Mvc;

namespace BookWorm.Catalog.Features.Books.List;

internal sealed class ListBooksEndpoint
    : IEndpoint<Ok<PagedResult<BookDto>>, ListBooksQuery, ISender>
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapQuery(
                BookConstants.Route,
                async (
                    [FromBody] ListBooksQuery? query,
                    ISender sender,
                    CancellationToken cancellationToken
                ) => await HandleAsync(query ?? new(), sender, cancellationToken)
            )
            .WithPaginationHeaders()
            .ProducesQuery<PagedResult<BookDto>>(true)
            .WithTags(BookConstants.Tag)
            .WithName(nameof(ListBooksEndpoint))
            .WithSummary("List Books")
            .WithDescription("List books in the catalog with filtering and pagination")
            .MapToApiVersion(ApiVersions.V1)
            .RequirePerUserRateLimit();
    }

    public async Task<Ok<PagedResult<BookDto>>> HandleAsync(
        ListBooksQuery query,
        ISender sender,
        CancellationToken cancellationToken = default
    )
    {
        var result = await sender.Send(query, cancellationToken);
        return TypedResults.Ok(result);
    }
}
