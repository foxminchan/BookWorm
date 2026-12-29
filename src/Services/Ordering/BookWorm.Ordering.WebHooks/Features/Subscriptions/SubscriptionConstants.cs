namespace BookWorm.Ordering.WebHooks.Features.Subscriptions;

internal static class SubscriptionConstants
{
    public const string Route = "/webhooks/subscriptions";
    public const string ItemRoute = "/webhooks/subscriptions/{id:guid}";
    public const string RotateSecretRoute = "/webhooks/subscriptions/{id:guid}/rotate-secret";
    public const string Tag = "Webhook Subscriptions";
}
