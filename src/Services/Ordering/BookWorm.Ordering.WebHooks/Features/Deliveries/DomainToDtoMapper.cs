namespace BookWorm.Ordering.WebHooks.Features.Deliveries;

internal static class DomainToDtoMapper
{
    public static WebhookDeliveryDto ToDeliveryDto(this WebhookDelivery delivery)
    {
        return new(
            delivery.Id,
            delivery.SubscriptionId,
            delivery.EventId,
            delivery.EventType,
            delivery.Status,
            delivery.AttemptCount,
            delivery.LastResponseStatusCode,
            delivery.LastError,
            delivery.CreatedAt,
            delivery.DeliveredAt
        );
    }

    public static IReadOnlyList<WebhookDeliveryDto> ToDeliveryDtos(
        this IEnumerable<WebhookDelivery> deliveries
    )
    {
        return [.. deliveries.Select(ToDeliveryDto)];
    }
}
