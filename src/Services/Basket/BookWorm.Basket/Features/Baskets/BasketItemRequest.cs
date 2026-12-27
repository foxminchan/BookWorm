namespace BookWorm.Basket.Features.Baskets;

internal sealed record BasketItemRequest(
    [StringSyntax(StringSyntaxAttribute.GuidFormat)] string Id,
    int Quantity
);
