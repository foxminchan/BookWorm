namespace BookWorm.Ordering.WebHooks.Infrastructure.Delivery;

internal interface IWebhookSecretGenerator
{
    string Generate();
}
