namespace BookWorm.Ordering.Features.Orders;

internal sealed record OrderEventHistoryDto(
    long Sequence,
    long Version,
    string EventType,
    DateTimeOffset Timestamp,
    Status? Status,
    decimal? TotalPrice
);
