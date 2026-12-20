namespace BookWorm.Basket.Features;

internal sealed record BasketItemRequest(
    [StringSyntax(StringSyntaxAttribute.GuidFormat)] string Id,
    int Quantity
);
