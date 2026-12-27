namespace BookWorm.Basket.Features.Wishlist;

internal static class WishlistConstants
{
    public const string Tag = nameof(Wishlist);
    public const string Route = "/wishlist";
    public const string ItemRoute = "/wishlist/items/{bookId:guid}";
}

internal sealed record WishlistDto(IReadOnlyList<WishlistItemDto> Items);

internal sealed record WishlistItemDto(
    [StringSyntax(StringSyntaxAttribute.GuidFormat)] string Id,
    DateTime AddedAt,
    string? Name = null,
    decimal Price = 0,
    decimal? PriceSale = null
);
