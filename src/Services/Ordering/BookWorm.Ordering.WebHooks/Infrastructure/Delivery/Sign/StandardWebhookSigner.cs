using System.Security.Cryptography;
using System.Text;
using BookWorm.Ordering.WebHooks.Infrastructure.Delivery.Secret;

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

        var signedContent = $"{webhookId}.{timestampSeconds}.{payload}";
        var contentBytes = Encoding.UTF8.GetBytes(signedContent);

        var signatures = new string[secrets.Count];
        for (var i = 0; i < secrets.Count; i++)
        {
            var keyBytes = DecodeSecret(secrets[i]);
            var hash = HMACSHA256.HashData(keyBytes, contentBytes);
            signatures[i] = $"v1,{Convert.ToBase64String(hash)}";
        }

        return string.Join(' ', signatures);
    }

    private static byte[] DecodeSecret(string secret)
    {
        var raw = secret.StartsWith(WebhookSecretGenerator.Prefix, StringComparison.Ordinal)
            ? secret[WebhookSecretGenerator.Prefix.Length..]
            : secret;

        try
        {
            return Convert.FromBase64String(raw);
        }
        catch (FormatException)
        {
            return Encoding.UTF8.GetBytes(raw);
        }
    }
}
