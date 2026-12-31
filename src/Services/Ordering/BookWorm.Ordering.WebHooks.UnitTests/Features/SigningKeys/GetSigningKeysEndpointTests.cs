using System.ComponentModel.DataAnnotations;
using System.Security.Cryptography;
using BookWorm.Ordering.WebHooks.Configurations;
using BookWorm.Ordering.WebHooks.Features.SigningKeys.Get;
using BookWorm.Ordering.WebHooks.Infrastructure.Delivery.Sign;
using Microsoft.Extensions.Options;
using StandardWebhooks;

namespace BookWorm.Ordering.WebHooks.UnitTests.Features.SigningKeys;

public sealed class GetSigningKeysEndpointTests
{
    private static (string PrivateKey, string PublicKey) GenerateEphemeralEd25519KeyPair()
    {
        var privateKey = $"whsk_{Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))}";
        var signer = new WebhookAsymmetricSigner(privateKey);
        return (privateKey, signer.PublicKey());
    }

    private static IOptionsMonitor<WebHooksOptions> CreateOptionsMonitor(WebHooksOptions options)
    {
        var monitor = new Mock<IOptionsMonitor<WebHooksOptions>>();
        monitor.Setup(m => m.CurrentValue).Returns(options);
        return monitor.Object;
    }

    [Test]
    public async Task GivenDualModeWithKeys_WhenHandlingGetSigningKeys_ThenShouldReturnPublicKeysOnlyNewestFirst()
    {
        var (oldPriv, oldPub) = GenerateEphemeralEd25519KeyPair();
        var (newPriv, newPub) = GenerateEphemeralEd25519KeyPair();
        var options = new WebHooksOptions
        {
            SigningMode = WebhookSigningMode.Dual,
            AsymmetricSigningKeys = [newPriv, oldPriv],
            SigningKeyId = "2026-q4",
        };
        var monitor = CreateOptionsMonitor(options);
        var signer = new StandardWebhookSigner(monitor);
        var endpoint = new GetSigningKeysEndpoint();

        var response = await endpoint.HandleAsync(signer, monitor);

        response.Value.ShouldNotBeNull();
        response.Value.SigningMode.ShouldBe(WebhookSigningMode.Dual);
        response.Value.SignatureVersions.ShouldBe("v1 v2a");
        response.Value.KeyId.ShouldBe("2026-q4");
        response.Value.PublicKeys.ShouldBe([newPub, oldPub]);

        foreach (var key in response.Value.PublicKeys)
        {
            key.ShouldStartWith(WebHooksOptions.PublicKeyPrefix);
            key.ShouldNotStartWith(WebHooksOptions.PrivateKeyPrefix);
        }

        response.Value.PublicKeys.ShouldNotContain(newPriv);
        response.Value.PublicKeys.ShouldNotContain(oldPriv);
    }

    [Test]
    public void GivenInvalidAsymmetricKeyPrefix_WhenValidatingOptions_ThenShouldFailWithoutEchoingSecret()
    {
        const string fakeInvalidSecret = "not-a-valid-whsk-secret-value";
        var options = new WebHooksOptions
        {
            SigningMode = WebhookSigningMode.Dual,
            AsymmetricSigningKeys = [fakeInvalidSecret],
        };

        var results = options.Validate(new ValidationContext(options)).ToList();

        results.Count.ShouldBe(1);
        var errorMessage = results[0].ErrorMessage;
        errorMessage.ShouldNotBeNull();
        errorMessage.ShouldNotContain(fakeInvalidSecret);
    }

    [Test]
    public void GivenAsymmetricModeWithoutKeys_WhenValidatingOptions_ThenShouldFail()
    {
        var options = new WebHooksOptions
        {
            SigningMode = WebhookSigningMode.Asymmetric,
            AsymmetricSigningKeys = [],
        };

        var results = options.Validate(new ValidationContext(options)).ToList();

        results.Count.ShouldBe(1);
    }
}
