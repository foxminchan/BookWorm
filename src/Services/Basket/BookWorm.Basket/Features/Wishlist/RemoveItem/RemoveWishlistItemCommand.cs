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
        var bookId = BookId.From(request.BookId);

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
            throw NotFoundException.For<WishlistItem>(request.BookId.ToString("D"));
        }

        return !saved
            ? throw new BasketCreatedException("Failed to save the wishlist.")
            : Unit.Value;
    }

    private sealed class RemovalState
    {
        public bool Removed { get; set; }
    }
}
