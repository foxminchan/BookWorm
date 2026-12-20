namespace BookWorm.Ordering.Features.Orders;

internal sealed record OrderSummaryDto(Guid Id, Status Status, decimal TotalPrice, long Version)
    : IHasVersion;
