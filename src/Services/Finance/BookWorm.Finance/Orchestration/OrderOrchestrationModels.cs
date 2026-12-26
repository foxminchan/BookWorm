using BookWorm.Contracts;

namespace BookWorm.Finance.Orchestration;

public sealed record OrderOrchestrationInput(
    Guid OrderId,
    Guid BasketId,
    string? FullName,
    string? Email,
    decimal TotalMoney,
    int MaxAttempts,
    TimeSpan MaxRetryTimeout,
    string? ItemsJson = null
);

public sealed record OrderOrchestrationResult(
    Guid OrderId,
    Guid BasketId,
    string? FullName,
    string? Email,
    decimal TotalMoney,
    OrderStatus FinalStatus,
    int TimeoutRetryCount,
    DateTime OrderPlacedDate,
    string? FailureReason = null
);

internal sealed record ExternalEventTasks(
    Task<StockReservedIntegrationEvent> StockReserved,
    Task<StockReservationFailedIntegrationEvent> StockReservationFailed,
    Task<BasketDeletedCompleteIntegrationEvent> BasketDeletedComplete,
    Task<BasketDeletedFailedIntegrationEvent> BasketDeletedFailed,
    Task<OrderStatusChangedToCompleteIntegrationEvent> OrderCompleted,
    Task<OrderStatusChangedToCancelIntegrationEvent> OrderCancelled
);

[ExcludeFromCodeCoverage]
internal static class OrderOrchestrationExternalEvents
{
    public const string StockReserved = nameof(StockReservedIntegrationEvent);
    public const string StockReservationFailed = nameof(StockReservationFailedIntegrationEvent);
    public const string BasketDeletedComplete = nameof(BasketDeletedCompleteIntegrationEvent);
    public const string BasketDeletedFailed = nameof(BasketDeletedFailedIntegrationEvent);
    public const string OrderCompleted = nameof(OrderStatusChangedToCompleteIntegrationEvent);
    public const string OrderCancelled = nameof(OrderStatusChangedToCancelIntegrationEvent);
}
