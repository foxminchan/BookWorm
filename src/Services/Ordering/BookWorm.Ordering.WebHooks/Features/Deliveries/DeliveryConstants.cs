namespace BookWorm.Ordering.WebHooks.Features.Deliveries;

internal static class DeliveryConstants
{
    public const string Route = "/webhooks/subscriptions/{subscriptionId:guid}/deliveries";
    public const string ReplayRoute = "/webhooks/deliveries/{id:guid}/replay";
    public const string Tag = "Webhook Deliveries";
}
