using BookWorm.Ordering.WebHooks.Domain.Events;

namespace BookWorm.Ordering.WebHooks.Features.Subscriptions.DomainEventHandlers;

/// <summary>
///     Handles <see cref="WebhookSubscriptionAutoDisabledDomainEvent" /> notifications by emitting a structured error
///     alert.
/// </summary>
internal sealed class WebhookSubscriptionAutoDisabledDomainEventHandler(
    ILogger<WebhookSubscriptionAutoDisabledDomainEventHandler> logger
) : INotificationHandler<WebhookSubscriptionAutoDisabledDomainEvent>
{
    public ValueTask Handle(
        WebhookSubscriptionAutoDisabledDomainEvent notification,
        CancellationToken cancellationToken
    )
    {
        logger.LogError(
            "Webhook subscription {SubscriptionId} ({TargetUrl}) was automatically disabled after {ConsecutiveFailureCount} consecutive terminal delivery failures. Reason: {DisabledReason}",
            notification.SubscriptionId,
            notification.TargetUrl,
            notification.ConsecutiveFailureCount,
            notification.Reason
        );

        return ValueTask.CompletedTask;
    }
}
