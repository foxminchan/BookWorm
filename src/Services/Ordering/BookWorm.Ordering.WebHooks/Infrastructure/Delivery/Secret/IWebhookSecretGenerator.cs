namespace BookWorm.Ordering.WebHooks.Infrastructure.Delivery.Secret;

internal interface IWebhookSecretGenerator
{
    string Generate();
}
