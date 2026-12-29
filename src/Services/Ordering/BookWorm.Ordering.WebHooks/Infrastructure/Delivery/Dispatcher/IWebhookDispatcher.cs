namespace BookWorm.Ordering.WebHooks.Infrastructure.Delivery.Dispatcher;

public interface IWebhookDispatcher
{
    Task<WebhookDispatchResult> DispatchAsync(
        WebhookSubscription subscription,
        WebhookDelivery delivery,
        CancellationToken cancellationToken = default
    );
}
