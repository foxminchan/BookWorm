namespace BookWorm.Basket.Features.Wishlist.RemoveItem;

internal sealed record RemoveWishlistItemCommand(Guid BookId) : ICommand;

internal sealed class RemoveWishlistItemHandler(
    IWishlistRepository repository,
    ClaimsPrincipal claimsPrincipal
) : ICommandHandler<RemoveWishlistItemCommand>
{
    public async ValueTask<Unit> Handle(
        RemoveWishlistItemCommand request,
        CancellationToken cancellationToken
    )
    {
        var userId = claimsPrincipal.GetRequiredUserId();
        var bookId = request.BookId.ToString();

        var wishlist = await repository.GetWishlistAsync(userId);

        if (wishlist is null || !wishlist.RemoveItem(bookId))
        {
            throw NotFoundException.For<WishlistItem>(bookId);
        }

        if (!await repository.SaveWishlistAsync(wishlist))
        {
            throw new BasketCreatedException("An error occurred while saving the wishlist.");
        }

        return Unit.Value;
    }
}
