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

        var wishlist = await repository.GetWishlistAsync(userId);

        // A customer who has never saved a book has an empty wishlist, not a missing one.
        return wishlist.ToWishlistDto();
    }
}
