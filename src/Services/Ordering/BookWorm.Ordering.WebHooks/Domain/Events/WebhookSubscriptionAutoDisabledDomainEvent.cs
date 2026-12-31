namespace BookWorm.Ordering.WebHooks.Domain.Events;

public sealed class WebhookSubscriptionAutoDisabledDomainEvent(
    WebhookSubscriptionId subscriptionId,
    string targetUrl,
    int consecutiveFailureCount,
    string reason
) : DomainEvent
{
    public WebhookSubscriptionId SubscriptionId { get; } = subscriptionId;
    public string TargetUrl { get; } = targetUrl;
    public int ConsecutiveFailureCount { get; } = consecutiveFailureCount;
    public string Reason { get; } = reason;
}
