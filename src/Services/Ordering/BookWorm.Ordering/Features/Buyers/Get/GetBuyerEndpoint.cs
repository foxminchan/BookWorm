namespace BookWorm.Ordering.Features.Buyers.Get;

internal sealed class GetBuyerEndpoint : IEndpoint<Ok<BuyerDto>, GetBuyerQuery, ISender>
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet(
                BuyerConstants.MeRoute,
                async (
                    [AsParameters] GetBuyerQuery query,
                    ISender sender,
                    CancellationToken cancellationToken
                ) => await HandleAsync(query, sender, cancellationToken)
            )
            .ProducesGet<BuyerDto>(hasNotFound: true)
            .WithTags(BuyerConstants.Tag)
            .WithName(nameof(GetBuyerEndpoint))
            .WithSummary("Get Buyer")
            .WithDescription("Get the current buyer's information")
            .MapToApiVersion(ApiVersions.V1)
            .RequireAuthorization()
            .RequirePerUserRateLimit();
    }

    public async Task<Ok<BuyerDto>> HandleAsync(
        GetBuyerQuery query,
        ISender sender,
        CancellationToken cancellationToken = default
    )
    {
        var result = await sender.Send(query, cancellationToken);

        return TypedResults.Ok(result);
    }
}
