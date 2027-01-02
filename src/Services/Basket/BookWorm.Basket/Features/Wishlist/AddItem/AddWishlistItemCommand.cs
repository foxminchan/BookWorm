using Grpc.Core;
using Microsoft.Identity.Web;

namespace BookWorm.Basket.Features.Wishlist.AddItem;

internal sealed record AddWishlistItemCommand(Guid BookId) : ICommand;

internal sealed class AddWishlistItemHandler(
    IWishlistRepository repository,
    IBookService bookService,
    ClaimsPrincipal claimsPrincipal,
    TimeProvider timeProvider
) : ICommandHandler<AddWishlistItemCommand>
{
    public async ValueTask<Unit> Handle(
        AddWishlistItemCommand request,
        CancellationToken cancellationToken
    )
    {
        var userId = claimsPrincipal.GetRequiredUserId();
        var bookId = BookId.From(request.BookId);
        var bookIdString = request.BookId.ToString("D");

        var existing = await repository.GetWishlistAsync(userId, cancellationToken);

        if (existing?.Contains(bookId) == true)
        {
            return Unit.Value;
        }

        await EnsureBookExistsAsync(bookIdString, cancellationToken);

        var fullName = claimsPrincipal[ClaimConstants.Name];
        var email = claimsPrincipal[ClaimTypes.Email];
        var addedAt = timeProvider.GetUtcNow().UtcDateTime;

        var saved = await repository.UpdateWishlistAsync(
            userId,
            wishlist =>
            {
                wishlist ??= new(userId);

                if (wishlist.Contains(bookId))
                {
                    return null;
                }

                wishlist.UpdateContact(fullName, email);
                wishlist.AddItem(bookId, addedAt);
                return wishlist;
            },
            cancellationToken
        );

        if (!saved)
        {
            throw new BasketCreatedException("Failed to save the wishlist.");
        }

        return Unit.Value;
    }

    private async Task EnsureBookExistsAsync(string bookId, CancellationToken cancellationToken)
    {
        try
        {
            if (await bookService.GetBookByIdAsync(bookId, cancellationToken) is null)
            {
                throw new NotFoundException($"Book with id {bookId} not found.");
            }
        }
        catch (RpcException ex) when (ex.StatusCode == StatusCode.NotFound)
        {
            throw new NotFoundException($"Book with id {bookId} not found.");
        }
    }
}
