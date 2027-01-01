using System.ComponentModel.DataAnnotations;
using StandardWebhooks;

namespace BookWorm.Ordering.WebHooks.Configurations;

public sealed class WebHooksOptions : IValidatableObject
{
    public const string SectionName = "WebHooks";
    public const string PrivateKeyPrefix = "whsk_";
    public const string PublicKeyPrefix = "whpk_";

    public bool AllowInsecureHttp { get; set; }

    public bool AllowPrivateNetworks { get; set; }

    [Range(1, 120)]
    public int TimeoutSeconds { get; set; } = 10;

    [Range(1, 168)]
    public int DefaultRotationGracePeriodHours { get; set; } = 24;

    [Range(1, 100)]
    public int AutoDisableFailureThreshold { get; set; } = 10;

    public WebhookSigningMode SigningMode { get; set; } = WebhookSigningMode.Dual;

    /// <summary>
    ///     Active asymmetric Ed25519 signing keys (<c>whsk_</c>-prefixed), ordered newest first for rotation.
    ///     Never commit real private keys into configuration files or log their values.
    /// </summary>
    public IReadOnlyList<string> AsymmetricSigningKeys { get; set; } = [];

    /// <summary>
    ///     Optional metadata identifier for the active asymmetric signing key set.
    /// </summary>
    public string? SigningKeyId { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        var configuredKeys = AsymmetricSigningKeys
            .Where(static k => !string.IsNullOrWhiteSpace(k))
            .ToArray();

        if (SigningMode == WebhookSigningMode.Asymmetric && configuredKeys.Length == 0)
        {
            yield return new(
                $"At least one '{PrivateKeyPrefix}' key must be configured in "
                    + $"'{SectionName}:{nameof(AsymmetricSigningKeys)}' when "
                    + $"{nameof(SigningMode)} is {nameof(WebhookSigningMode.Asymmetric)}.",
                [nameof(AsymmetricSigningKeys)]
            );
        }

        for (var i = 0; i < configuredKeys.Length; i++)
        {
            var key = configuredKeys[i];
            if (!key.StartsWith(PrivateKeyPrefix, StringComparison.Ordinal))
            {
                yield return new(
                    $"Asymmetric signing key at index {i} must start with '{PrivateKeyPrefix}'.",
                    [nameof(AsymmetricSigningKeys)]
                );
                continue;
            }

            var isValid = true;
            try
            {
                _ = new WebhookAsymmetricSigner(key);
            }
            catch (Exception)
            {
                isValid = false;
            }

            if (!isValid)
            {
                yield return new(
                    $"Asymmetric signing key at index {i} is not a valid Ed25519 private key.",
                    [nameof(AsymmetricSigningKeys)]
                );
            }
        }
    }
}
