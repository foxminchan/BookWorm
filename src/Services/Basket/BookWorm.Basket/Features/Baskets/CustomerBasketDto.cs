namespace BookWorm.Basket.Features.Baskets;

internal static class BasketConstants
{
    public const string Tag = nameof(Basket);
    public const string Route = "";
}

internal sealed record CustomerBasketDto(CustomerId? Id, IReadOnlyList<BasketItemDto> Items);

internal sealed record BasketItemDto(
    [StringSyntax(StringSyntaxAttribute.GuidFormat)] string? Id,
    int Quantity,
    string? Name = null,
    decimal Price = 0,
    decimal? PriceSale = null
);
