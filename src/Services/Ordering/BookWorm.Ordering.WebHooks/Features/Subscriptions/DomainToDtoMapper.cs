namespace BookWorm.Ordering.WebHooks.Features.Subscriptions;

internal static class DomainToDtoMapper
{
    public static WebhookSubscriptionDto ToSubscriptionDto(this WebhookSubscription subscription)
    {
        return new(
            subscription.Id,
            subscription.Name,
            subscription.TargetUrl,
            MaskSecret(subscription.SigningSecret),
            !string.IsNullOrWhiteSpace(subscription.PreviousSigningSecret),
            subscription.PreviousSecretExpiresAt,
            subscription.IsActive,
            subscription.EventTypes.ToList(),
            subscription.CreatedAt,
            subscription.LastModifiedAt,
            subscription.ConsecutiveFailureCount,
            subscription.DisabledReason
        );
    }

    public static IReadOnlyList<WebhookSubscriptionDto> ToSubscriptionDtos(
        this IEnumerable<WebhookSubscription> subscriptions
    )
    {
        return [.. subscriptions.Select(ToSubscriptionDto)];
    }

    internal static string MaskSecret(string secret)
    {
        if (string.IsNullOrWhiteSpace(secret) || secret.Length <= 4)
        {
            return "****";
        }

        const string prefix = "whsec_";
        var tail = secret[^4..];
        return secret.StartsWith(prefix, StringComparison.Ordinal)
            ? $"{prefix}****{tail}"
            : $"****{tail}";
    }
}
