using BookWorm.SharedKernel.Results;

namespace BookWorm.Ordering.Features.Buyers.List;

internal sealed class ListBuyersEndpoint
    : IEndpoint<Ok<PagedResult<BuyerDto>>, ListBuyersQuery, ISender>
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet(
                "/buyers",
                async (
                    [AsParameters] ListBuyersQuery query,
                    ISender sender,
                    CancellationToken cancellationToken
                ) => await HandleAsync(query, sender, cancellationToken)
            )
            .ProducesGet<PagedResult<BuyerDto>>()
            .WithPaginationHeaders()
            .WithTags(nameof(Buyer))
            .WithName(nameof(ListBuyersEndpoint))
            .WithSummary("List Buyers")
            .WithDescription("List all buyers with pagination options")
            .MapToApiVersion(ApiVersions.V1)
            .RequireAuthorization(Authorization.Policies.Admin)
            .RequirePerUserRateLimit();
    }

    public async Task<Ok<PagedResult<BuyerDto>>> HandleAsync(
        ListBuyersQuery query,
        ISender sender,
        CancellationToken cancellationToken = default
    )
    {
        var result = await sender.Send(query, cancellationToken);

        return TypedResults.Ok(result);
    }
}
