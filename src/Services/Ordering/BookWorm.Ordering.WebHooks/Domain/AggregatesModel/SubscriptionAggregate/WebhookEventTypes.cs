namespace BookWorm.Ordering.WebHooks.Domain.AggregatesModel.SubscriptionAggregate;

internal static class WebhookEventTypes
{
    public const string OrderPlaced = "order.placed";
    public const string OrderCompleted = "order.completed";
    public const string OrderCancelled = "order.cancelled";

    public static IReadOnlySet<string> All { get; } =
        new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            OrderPlaced,
            OrderCompleted,
            OrderCancelled,
        };

    /// <summary>
    ///     Determines whether the specified event type is supported for outbound order webhooks.
    /// </summary>
    /// <param name="eventType">The event type name to validate.</param>
    /// <returns><see langword="true" /> if supported; otherwise, <see langword="false" />.</returns>
    public static bool IsSupported(string eventType)
    {
        return !string.IsNullOrWhiteSpace(eventType) && All.Contains(eventType.Trim());
    }
}
