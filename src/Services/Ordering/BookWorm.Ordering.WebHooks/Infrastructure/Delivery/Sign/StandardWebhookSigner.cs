using BookWorm.Ordering.WebHooks.Configurations;
using StandardWebhooks;

namespace BookWorm.Ordering.WebHooks.Infrastructure.Delivery.Sign;

internal sealed class StandardWebhookSigner(IOptionsMonitor<WebHooksOptions> optionsMonitor)
    : IWebhookSigner
{
    private CachedAsymmetricKeys? _cachedKeys;

    public string Sign(
        string webhookId,
        long timestampSeconds,
        string payload,
        IReadOnlyList<string> secrets,
        string? endpointId = null
    )
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(webhookId);
        ArgumentNullException.ThrowIfNull(payload);
        ArgumentNullException.ThrowIfNull(secrets);

        var options = optionsMonitor.CurrentValue;
        var mode = options.SigningMode;
        var includeSymmetric = mode is WebhookSigningMode.Symmetric or WebhookSigningMode.Dual;
        var includeAsymmetric = mode is WebhookSigningMode.Asymmetric or WebhookSigningMode.Dual;

        var timestamp = DateTimeOffset.FromUnixTimeSeconds(timestampSeconds);
        var signatures = new List<string>();

        if (includeSymmetric)
        {
            if (secrets.Count == 0)
            {
                throw new ArgumentException(
                    "At least one signing secret is required for symmetric signing.",
                    nameof(secrets)
                );
            }

            foreach (var secret in secrets)
            {
                var webhook = new Webhook(secret);
                signatures.Add(webhook.Sign(webhookId, timestamp, payload));
            }
        }

        if (includeAsymmetric)
        {
            var asymmetricKeys = GetOrBuildAsymmetricKeys(options.AsymmetricSigningKeys);

            if (mode == WebhookSigningMode.Asymmetric && asymmetricKeys.Signers.Count == 0)
            {
                throw new InvalidOperationException(
                    $"At least one '{WebHooksOptions.PrivateKeyPrefix}' asymmetric signing key is required when SigningMode is Asymmetric."
                );
            }

            if (asymmetricKeys.Signers.Count > 0)
            {
                ArgumentException.ThrowIfNullOrWhiteSpace(endpointId);

                foreach (var signer in asymmetricKeys.Signers)
                {
                    signatures.Add(signer.Sign(endpointId, webhookId, timestamp, payload));
                }
            }
        }

        if (signatures.Count == 0)
        {
            throw new InvalidOperationException("No webhook signatures were produced.");
        }

        return string.Join(' ', signatures);
    }

    public IReadOnlyList<string> GetPublicKeys()
    {
        var options = optionsMonitor.CurrentValue;
        if (options.SigningMode == WebhookSigningMode.Symmetric)
        {
            return [];
        }

        return GetOrBuildAsymmetricKeys(options.AsymmetricSigningKeys).PublicKeys;
    }

    private CachedAsymmetricKeys GetOrBuildAsymmetricKeys(IReadOnlyList<string> configuredKeys)
    {
        var activeKeys = configuredKeys.Where(static k => !string.IsNullOrWhiteSpace(k)).ToArray();

        var cached = Volatile.Read(ref _cachedKeys);
        if (cached is not null && cached.RawKeys.SequenceEqual(activeKeys, StringComparer.Ordinal))
        {
            return cached;
        }

        var signers = new WebhookAsymmetricSigner[activeKeys.Length];
        var publicKeys = new string[activeKeys.Length];

        for (var i = 0; i < activeKeys.Length; i++)
        {
            var signer = new WebhookAsymmetricSigner(activeKeys[i]);
            signers[i] = signer;
            publicKeys[i] = signer.PublicKey();
        }

        var updated = new CachedAsymmetricKeys(activeKeys, signers, publicKeys);
        Volatile.Write(ref _cachedKeys, updated);
        return updated;
    }

    private sealed record CachedAsymmetricKeys(
        string[] RawKeys,
        IReadOnlyList<WebhookAsymmetricSigner> Signers,
        IReadOnlyList<string> PublicKeys
    );
}
