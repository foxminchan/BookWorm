namespace BookWorm.Ordering.Features.Buyers;

internal sealed record BuyerDto(
    BuyerId Id,
    [property: PIIData] string? Name,
    [property: PIIData] string? Address
);
