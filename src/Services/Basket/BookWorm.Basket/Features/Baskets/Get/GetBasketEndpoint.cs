namespace BookWorm.Basket.Features.Baskets.Get;

internal sealed class GetBasketEndpoint : IEndpoint<Ok<CustomerBasketDto>, ISender>
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet(
                BasketConstants.Route,
                async (ISender sender, CancellationToken cancellationToken) =>
                    await HandleAsync(sender, cancellationToken)
            )
            .ProducesGet<CustomerBasketDto>(hasNotFound: true)
            .WithTags(BasketConstants.Tag)
            .WithName(nameof(GetBasketEndpoint))
            .WithSummary("Get Basket")
            .WithDescription("Get the current user's basket")
            .MapToApiVersion(ApiVersions.V1)
            .RequireAuthorization()
            .RequirePerUserRateLimit();
    }

    public async Task<Ok<CustomerBasketDto>> HandleAsync(
        ISender sender,
        CancellationToken cancellationToken = default
    )
    {
        var result = await sender.Send(new GetBasketQuery(), cancellationToken);

        return TypedResults.Ok(result);
    }
}
