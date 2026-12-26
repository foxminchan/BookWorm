namespace BookWorm.Ordering.Features.Buyers;

internal static class BuyerConstants
{
    public const string Tag = nameof(Buyer);
    public const string Route = "/buyers";
    public const string ItemRoute = "/buyers/{id}";
    public const string MeRoute = "/buyers/me";
    public const string AddressRoute = "/buyers/address";
}

internal sealed record BuyerDto(
    BuyerId Id,
    [property: PIIData] string? Name,
    [property: PIIData] string? Address
);
