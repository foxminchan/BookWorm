namespace BookWorm.Basket.Features.Wishlist.Get;

internal sealed record GetWishlistQuery : IQuery<WishlistDto>;

internal sealed class GetWishlistHandler(
    IWishlistRepository repository,
    ClaimsPrincipal claimsPrincipal
) : IQueryHandler<GetWishlistQuery, WishlistDto>
{
    public async ValueTask<WishlistDto> Handle(
        GetWishlistQuery request,
        CancellationToken cancellationToken
    )
    {
        var userId = claimsPrincipal.GetRequiredUserId();

        var wishlist = await repository.GetWishlistAsync(userId, cancellationToken);

        return wishlist.ToWishlistDto();
    }
}
