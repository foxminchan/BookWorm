using System.ComponentModel;

namespace BookWorm.Basket.Features.Wishlist.RemoveItem;

internal sealed class RemoveWishlistItemEndpoint : IEndpoint<NoContent, Guid, ISender>
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapDelete(
                WishlistConstants.ItemRoute,
                async (
                    [Description("The unique identifier of the book to remove")] Guid bookId,
                    ISender sender,
                    CancellationToken cancellationToken
                ) => await HandleAsync(bookId, sender, cancellationToken)
            )
            .ProducesDelete()
            .WithTags(WishlistConstants.Tag)
            .WithName(nameof(RemoveWishlistItemEndpoint))
            .WithSummary("Remove Wishlist Item")
            .WithDescription("Remove a book from the current user's wishlist")
            .MapToApiVersion(ApiVersions.V1)
            .RequireAuthorization(Authorization.Policies.Write)
            .RequirePerUserRateLimit();
    }

    public async Task<NoContent> HandleAsync(
        Guid bookId,
        ISender sender,
        CancellationToken cancellationToken = default
    )
    {
        await sender.Send(new RemoveWishlistItemCommand(bookId), cancellationToken);

        return TypedResults.NoContent();
    }
}
