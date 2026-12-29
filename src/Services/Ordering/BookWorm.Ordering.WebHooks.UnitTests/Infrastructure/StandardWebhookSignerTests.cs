using System.Security.Cryptography;
using System.Text;
using BookWorm.Ordering.WebHooks.Infrastructure.Delivery;

namespace BookWorm.Ordering.WebHooks.UnitTests.Infrastructure;

public sealed class StandardWebhookSignerTests
{
    [Test]
    public void GivenPayloadAndSingleSecret_WhenSigning_ThenShouldMatchStandardWebhooksHmacSha256()
    {
        var signer = new StandardWebhookSigner();
        var rawKey = RandomNumberGenerator.GetBytes(32);
        var secret = $"whsec_{Convert.ToBase64String(rawKey)}";
        const string webhookId = "msg_123";
        const long timestamp = 1700000000;
        const string payload = """{"orderId":"1"}""";

        var signature = signer.Sign(webhookId, timestamp, payload, [secret]);

        var expectedHash = HMACSHA256.HashData(
            rawKey,
            Encoding.UTF8.GetBytes($"{webhookId}.{timestamp}.{payload}")
        );
        signature.ShouldBe($"v1,{Convert.ToBase64String(expectedHash)}");
    }

    [Test]
    public void GivenMultipleActiveSecrets_WhenSigning_ThenShouldEmitSpaceSeparatedSignatures()
    {
        var signer = new StandardWebhookSigner();
        var generator = new WebhookSecretGenerator();
        var secret1 = generator.Generate();
        var secret2 = generator.Generate();

        var signature = signer.Sign("msg_1", 1700000000, "{}", [secret1, secret2]);

        var parts = signature.Split(' ');
        parts.Length.ShouldBe(2);
        parts[0].ShouldStartWith("v1,");
        parts[1].ShouldStartWith("v1,");
        parts[0].ShouldNotBe(parts[1]);
    }
}
