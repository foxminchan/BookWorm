namespace BookWorm.Ordering.WebHooks.Infrastructure.Delivery;

public sealed record WebhookDispatchResult(
    bool Succeeded,
    int? StatusCode = null,
    string? Error = null
);

public interface IWebhookDispatcher
{
    Task<WebhookDispatchResult> DispatchAsync(
        WebhookSubscription subscription,
        WebhookDelivery delivery,
        CancellationToken cancellationToken = default
    );
}
