using BookWorm.Ordering.WebHooks.Configurations;
using StandardWebhooks;

namespace BookWorm.Ordering.WebHooks.Infrastructure.Delivery.Signer;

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
            AppendSymmetricSignatures(signatures, webhookId, timestamp, payload, secrets);
        }

        if (includeAsymmetric)
        {
            AppendAsymmetricSignatures(
                signatures,
                mode,
                options.AsymmetricSigningKeys,
                webhookId,
                timestamp,
                payload,
                endpointId
            );
        }

        return signatures.Count == 0
            ? throw new InvalidOperationException("No webhook signatures were produced.")
            : string.Join(' ', signatures);
    }

    public IReadOnlyList<string> GetPublicKeys()
    {
        var options = optionsMonitor.CurrentValue;
        return options.SigningMode == WebhookSigningMode.Symmetric
            ? []
            : GetOrBuildAsymmetricKeys(options.AsymmetricSigningKeys).PublicKeys;
    }

    private static void AppendSymmetricSignatures(
        List<string> signatures,
        string webhookId,
        DateTimeOffset timestamp,
        string payload,
        IReadOnlyList<string> secrets
    )
    {
        if (secrets.Count == 0)
        {
            throw new ArgumentException(
                "At least one signing secret is required for symmetric signing.",
                nameof(secrets)
            );
        }

        signatures.AddRange(
            secrets
                .Select(secret => new Webhook(secret))
                .Select(webhook => webhook.Sign(webhookId, timestamp, payload))
        );
    }

    private void AppendAsymmetricSignatures(
        List<string> signatures,
        WebhookSigningMode mode,
        IReadOnlyList<string> configuredKeys,
        string webhookId,
        DateTimeOffset timestamp,
        string payload,
        string? endpointId
    )
    {
        var asymmetricKeys = GetOrBuildAsymmetricKeys(configuredKeys);

        if (mode == WebhookSigningMode.Asymmetric && asymmetricKeys.Signers.Count == 0)
        {
            throw new InvalidOperationException(
                $"At least one '{WebHooksOptions.PrivateKeyPrefix}' asymmetric signing key "
                    + "is required when SigningMode is Asymmetric."
            );
        }

        if (asymmetricKeys.Signers.Count == 0)
        {
            return;
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(endpointId);

        signatures.AddRange(
            asymmetricKeys.Signers.Select(signer =>
                signer.Sign(endpointId, webhookId, timestamp, payload)
            )
        );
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
