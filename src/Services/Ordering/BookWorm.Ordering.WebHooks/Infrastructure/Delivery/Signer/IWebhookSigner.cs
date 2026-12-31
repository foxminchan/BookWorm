namespace BookWorm.Ordering.WebHooks.Infrastructure.Delivery.Signer;

internal interface IWebhookSigner
{
    string Sign(
        string webhookId,
        long timestampSeconds,
        string payload,
        IReadOnlyList<string> secrets,
        string? endpointId = null
    );

    IReadOnlyList<string> GetPublicKeys();
}
