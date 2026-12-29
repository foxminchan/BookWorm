namespace BookWorm.Ordering.WebHooks.Features.Deliveries;

internal sealed record WebhookDeliveryDto(
    WebhookDeliveryId Id,
    WebhookSubscriptionId SubscriptionId,
    string EventId,
    string EventType,
    WebhookDeliveryStatus Status,
    int AttemptCount,
    int? LastResponseStatusCode,
    string? LastError,
    DateTime CreatedAt,
    DateTime? DeliveredAt
);
