namespace BookWorm.Ordering.WebHooks.Infrastructure.Delivery;

internal interface IWebhookSigner
{
    string Sign(
        string webhookId,
        long timestampSeconds,
        string payload,
        IReadOnlyList<string> secrets
    );
}
