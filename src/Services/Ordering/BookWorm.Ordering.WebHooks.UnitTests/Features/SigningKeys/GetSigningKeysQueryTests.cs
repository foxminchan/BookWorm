using System.Security.Cryptography;
using BookWorm.Ordering.WebHooks.Configurations;
using BookWorm.Ordering.WebHooks.Features.SigningKeys.Get;
using BookWorm.Ordering.WebHooks.Infrastructure.Delivery.Signer;
using Microsoft.Extensions.Options;
using StandardWebhooks;

namespace BookWorm.Ordering.WebHooks.UnitTests.Features.SigningKeys;

public sealed class GetSigningKeysQueryTests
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
    public async Task GivenDualModeWithKeys_WhenHandlingGetSigningKeysQuery_ThenShouldReturnPublicKeysOnlyNewestFirst()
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
        var handler = new GetSigningKeysQueryHandler(signer, monitor);

        var result = await handler.Handle(new(), CancellationToken.None);

        result.ShouldNotBeNull();
        result.SigningMode.ShouldBe(WebhookSigningMode.Dual);
        result.SignatureVersions.ShouldBe("v1 v2a");
        result.KeyId.ShouldBe("2026-q4");
        result.PublicKeys.ShouldBe([newPub, oldPub]);

        foreach (var key in result.PublicKeys)
        {
            key.ShouldStartWith(WebHooksOptions.PublicKeyPrefix);
            key.ShouldNotStartWith(WebHooksOptions.PrivateKeyPrefix);
        }

        result.PublicKeys.ShouldNotContain(newPriv);
        result.PublicKeys.ShouldNotContain(oldPriv);
    }

    [Test]
    public async Task GivenSymmetricMode_WhenHandlingGetSigningKeysQuery_ThenShouldReturnV1Only()
    {
        var options = new WebHooksOptions
        {
            SigningMode = WebhookSigningMode.Symmetric,
            AsymmetricSigningKeys = [],
            SigningKeyId = null,
        };
        var monitor = CreateOptionsMonitor(options);
        var signer = new StandardWebhookSigner(monitor);
        var handler = new GetSigningKeysQueryHandler(signer, monitor);

        var result = await handler.Handle(new(), CancellationToken.None);

        result.SigningMode.ShouldBe(WebhookSigningMode.Symmetric);
        result.SignatureVersions.ShouldBe("v1");
        result.PublicKeys.ShouldBeEmpty();
        result.KeyId.ShouldBeNull();
    }

    [Test]
    public async Task GivenAsymmetricModeWithKeys_WhenHandlingGetSigningKeysQuery_ThenShouldReturnV2aOnly()
    {
        var (priv, pub) = GenerateEphemeralEd25519KeyPair();
        var options = new WebHooksOptions
        {
            SigningMode = WebhookSigningMode.Asymmetric,
            AsymmetricSigningKeys = [priv],
            SigningKeyId = "2027-q1",
        };
        var monitor = CreateOptionsMonitor(options);
        var signer = new StandardWebhookSigner(monitor);
        var handler = new GetSigningKeysQueryHandler(signer, monitor);

        var result = await handler.Handle(new(), CancellationToken.None);

        result.SigningMode.ShouldBe(WebhookSigningMode.Asymmetric);
        result.SignatureVersions.ShouldBe("v2a");
        result.PublicKeys.ShouldBe([pub]);
        result.KeyId.ShouldBe("2027-q1");
    }

    [Test]
    public async Task GivenDualModeWithoutPublicKeys_WhenHandlingGetSigningKeysQuery_ThenShouldReturnV1Only()
    {
        var options = new WebHooksOptions
        {
            SigningMode = WebhookSigningMode.Dual,
            AsymmetricSigningKeys = [],
            SigningKeyId = null,
        };
        var monitor = CreateOptionsMonitor(options);
        var signer = new StandardWebhookSigner(monitor);
        var handler = new GetSigningKeysQueryHandler(signer, monitor);

        var result = await handler.Handle(new(), CancellationToken.None);

        result.SigningMode.ShouldBe(WebhookSigningMode.Dual);
        result.SignatureVersions.ShouldBe("v1");
        result.PublicKeys.ShouldBeEmpty();
        result.KeyId.ShouldBeNull();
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

        var results = options.Validate(new(options)).ToList();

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

        var results = options.Validate(new(options)).ToList();

        results.Count.ShouldBe(1);
    }
}
