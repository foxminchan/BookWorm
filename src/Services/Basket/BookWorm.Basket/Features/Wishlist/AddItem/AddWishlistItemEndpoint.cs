using System.ComponentModel;

namespace BookWorm.Basket.Features.Wishlist.AddItem;

internal sealed class AddWishlistItemEndpoint : IEndpoint<NoContent, Guid, ISender>
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPut(
                WishlistConstants.ItemRoute,
                async (
                    [Description("The unique identifier of the book to save")] Guid bookId,
                    ISender sender,
                    CancellationToken cancellationToken
                ) => await HandleAsync(bookId, sender, cancellationToken)
            )
            .ProducesPut()
            .WithTags(WishlistConstants.Tag)
            .WithName(nameof(AddWishlistItemEndpoint))
            .WithSummary("Add Wishlist Item")
            .WithDescription(
                "Save a book to the current user's wishlist. Saving a book that is already in the wishlist has no effect"
            )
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
        await sender.Send(new AddWishlistItemCommand(bookId), cancellationToken);

        return TypedResults.NoContent();
    }
}
