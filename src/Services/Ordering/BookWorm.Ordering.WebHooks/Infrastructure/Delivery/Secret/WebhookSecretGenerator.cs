using System.Security.Cryptography;

namespace BookWorm.Ordering.WebHooks.Infrastructure.Delivery.Secret;

internal sealed class WebhookSecretGenerator : IWebhookSecretGenerator
{
    private const string Prefix = "whsec_";

    public string Generate()
    {
        var bytes = RandomNumberGenerator.GetBytes(32);
        return $"{Prefix}{Convert.ToBase64String(bytes)}";
    }
}
