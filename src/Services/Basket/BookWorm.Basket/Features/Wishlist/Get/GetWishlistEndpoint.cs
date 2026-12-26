namespace BookWorm.Basket.Features.Wishlist.Get;

internal sealed class GetWishlistEndpoint : IEndpoint<Ok<WishlistDto>, ISender>
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet(
                WishlistConstants.Route,
                async (ISender sender, CancellationToken cancellationToken) =>
                    await HandleAsync(sender, cancellationToken)
            )
            .ProducesGet<WishlistDto>()
            .WithTags(WishlistConstants.Tag)
            .WithName(nameof(GetWishlistEndpoint))
            .WithSummary("Get Wishlist")
            .WithDescription("Get the books the current user saved to their wishlist")
            .MapToApiVersion(ApiVersions.V1)
            .RequireAuthorization()
            .RequirePerUserRateLimit();
    }

    public async Task<Ok<WishlistDto>> HandleAsync(
        ISender sender,
        CancellationToken cancellationToken = default
    )
    {
        var result = await sender.Send(new GetWishlistQuery(), cancellationToken);

        return TypedResults.Ok(result);
    }
}
