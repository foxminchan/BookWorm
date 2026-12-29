namespace BookWorm.Ordering.WebHooks.IntegrationEvents;

internal sealed record WebhookOrderPayload(
    Guid EventId,
    string EventType,
    DateTime OccurredAt,
    Guid OrderId,
    Guid BasketId,
    string? FullName,
    string? Email,
    decimal TotalMoney,
    string? ItemsJson = null
);
