using StandardWebhooks;

namespace BookWorm.Ordering.WebHooks.Infrastructure.Delivery.Sign;

internal sealed class StandardWebhookSigner : IWebhookSigner
{
    public string Sign(
        string webhookId,
        long timestampSeconds,
        string payload,
        IReadOnlyList<string> secrets
    )
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(webhookId);
        ArgumentNullException.ThrowIfNull(payload);
        ArgumentNullException.ThrowIfNull(secrets);

        if (secrets.Count == 0)
        {
            throw new ArgumentException(
                "At least one signing secret is required.",
                nameof(secrets)
            );
        }

        var timestamp = DateTimeOffset.FromUnixTimeSeconds(timestampSeconds);
        var signatures = new string[secrets.Count];
        for (var i = 0; i < secrets.Count; i++)
        {
            var webhook = new Webhook(secrets[i]);
            signatures[i] = webhook.Sign(webhookId, timestamp, payload);
        }

        return string.Join(' ', signatures);
    }
}
