namespace BookWorm.Ordering.WebHooks.Features.Subscriptions;

internal sealed record WebhookSubscriptionDto(
    WebhookSubscriptionId Id,
    string Name,
    string TargetUrl,
    string MaskedSigningSecret,
    bool HasPreviousSecret,
    DateTime? PreviousSecretExpiresAt,
    bool IsActive,
    IReadOnlyList<string> EventTypes,
    DateTime CreatedAt,
    DateTime? LastModifiedAt
);

internal sealed record CreateWebhookSubscriptionResponse(
    WebhookSubscriptionId Id,
    string Name,
    string TargetUrl,
    string SigningSecret,
    bool IsActive,
    IReadOnlyList<string> EventTypes,
    DateTime CreatedAt
);

internal sealed record RotateWebhookSecretResponse(
    WebhookSubscriptionId Id,
    string SigningSecret,
    DateTime? PreviousSecretExpiresAt
);
