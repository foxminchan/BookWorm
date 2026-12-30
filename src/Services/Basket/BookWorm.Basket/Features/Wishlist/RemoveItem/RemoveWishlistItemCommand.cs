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

        var removed = false;

        var saved = await repository.UpdateWishlistAsync(
            userId,
            wishlist =>
            {
                if (wishlist is null || !wishlist.RemoveItem(bookId))
                {
                    removed = false;
                    return null;
                }

                removed = true;
                return wishlist;
            },
            cancellationToken
        );

        if (!removed)
        {
            throw NotFoundException.For<WishlistItem>(bookId);
        }

        if (!saved)
        {
            throw new BasketCreatedException("An error occurred while saving the wishlist.");
        }

        return Unit.Value;
    }
}
