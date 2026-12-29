using System.Net;
using BookWorm.Ordering.WebHooks.Configurations;
using BookWorm.Ordering.WebHooks.Infrastructure.Delivery;
using Microsoft.Extensions.Options;

namespace BookWorm.Ordering.WebHooks.UnitTests.Infrastructure;

public sealed class WebhookUrlValidatorTests
{
    private static WebhookUrlValidator CreateValidator(
        WebHooksOptions options,
        Func<string, CancellationToken, Task<IPAddress[]>>? dnsResolver = null
    )
    {
        var monitor = new Mock<IOptionsMonitor<WebHooksOptions>>();
        monitor.Setup(x => x.CurrentValue).Returns(options);
        return new(
            monitor.Object,
            dnsResolver ?? ((_, _) => Task.FromResult(new[] { IPAddress.Parse("93.184.216.34") }))
        );
    }

    [Test]
    [Arguments("http://partner.example.com/hook")]
    [Arguments("ftp://partner.example.com/hook")]
    [Arguments("https://localhost/hook")]
    [Arguments("https://127.0.0.1/hook")]
    [Arguments("https://10.0.0.5/hook")]
    [Arguments("https://169.254.169.254/latest/meta-data")]
    [Arguments("https://192.168.1.10/hook")]
    [Arguments("https://user:pass@partner.example.com/hook")]
    public async Task GivenBlockedOrInsecureUrlInProduction_WhenValidating_ThenShouldFail(
        string url
    )
    {
        var validator = CreateValidator(
            new() { AllowInsecureHttp = false, AllowPrivateNetworks = false }
        );

        var result = await validator.ValidateAsync(url);

        result.IsValid.ShouldBeFalse();
    }

    [Test]
    public async Task GivenHostnameResolvingToPrivateIp_WhenValidating_ThenShouldFail()
    {
        var validator = CreateValidator(
            new() { AllowInsecureHttp = false, AllowPrivateNetworks = false },
            (_, _) => Task.FromResult(new[] { IPAddress.Parse("10.20.30.40") })
        );

        var result = await validator.ValidateAsync("https://internal.partner.com/hook");

        result.IsValid.ShouldBeFalse();
    }

    [Test]
    public async Task GivenPublicHttpsUrl_WhenValidating_ThenShouldSucceed()
    {
        var validator = CreateValidator(
            new() { AllowInsecureHttp = false, AllowPrivateNetworks = false }
        );

        var result = await validator.ValidateAsync("https://partner.example.com/webhooks");

        result.IsValid.ShouldBeTrue();
    }

    [Test]
    public async Task GivenLocalUrlWithDevOverrides_WhenValidating_ThenShouldSucceed()
    {
        var validator = CreateValidator(
            new() { AllowInsecureHttp = true, AllowPrivateNetworks = true }
        );

        var result = await validator.ValidateAsync("http://localhost:8080/webhooks");

        result.IsValid.ShouldBeTrue();
    }
}
