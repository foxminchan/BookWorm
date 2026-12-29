namespace BookWorm.Ordering.WebHooks.Infrastructure.Delivery.Dispatcher;

public interface IWebhookDispatcher
{
    /// <summary>
    ///     Sends a webhook delivery payload to the target URL configured on the specified subscription.
    /// </summary>
    /// <param name="subscription">The subscription containing the target endpoint and signing secrets.</param>
    /// <param name="delivery">The webhook delivery record to dispatch.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>A <see cref="WebhookDispatchResult" /> describing the delivery outcome.</returns>
    Task<WebhookDispatchResult> DispatchAsync(
        WebhookSubscription subscription,
        WebhookDelivery delivery,
        CancellationToken cancellationToken = default
    );
}
