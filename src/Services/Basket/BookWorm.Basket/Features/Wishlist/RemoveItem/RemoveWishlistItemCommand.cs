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

        var state = new RemovalState();

        var saved = await repository.UpdateWishlistAsync(
            userId,
            wishlist =>
            {
                if (wishlist is null || !wishlist.RemoveItem(bookId))
                {
                    state.Removed = false;
                    return null;
                }

                state.Removed = true;
                return wishlist;
            },
            cancellationToken
        );

        if (!state.Removed)
        {
            throw NotFoundException.For<WishlistItem>(bookId);
        }

        if (!saved)
        {
            throw new BasketCreatedException("An error occurred while saving the wishlist.");
        }

        return Unit.Value;
    }

    private sealed class RemovalState
    {
        public bool Removed { get; set; }
    }
}
