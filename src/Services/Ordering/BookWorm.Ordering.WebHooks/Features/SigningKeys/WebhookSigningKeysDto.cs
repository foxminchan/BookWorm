using BookWorm.Ordering.WebHooks.Configurations;

namespace BookWorm.Ordering.WebHooks.Features.SigningKeys;

public sealed record WebhookSigningKeysDto(
    [property: Description("Active webhook signing mode (Symmetric, Asymmetric, or Dual).")]
        WebhookSigningMode SigningMode,
    [property: Description(
        "Space-delimited signature version prefixes emitted on outbound deliveries (for example, 'v1', 'v2a', or 'v1 v2a')."
    )]
        string SignatureVersions,
    [property: Description(
        "Active whpk_-prefixed Ed25519 public keys ordered newest first for rotation. Private whsk_ keys are never exposed."
    )]
        IReadOnlyList<string> PublicKeys,
    [property: Description(
        "Optional metadata identifier for the active asymmetric signing key set."
    )]
        string? KeyId = null
);
