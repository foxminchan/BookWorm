using System.Net;
using System.Text;
using BookWorm.Ordering.WebHooks.Domain.AggregatesModel.DeliveryAggregate;
using BookWorm.Ordering.WebHooks.Domain.AggregatesModel.SubscriptionAggregate;
using BookWorm.Ordering.WebHooks.Infrastructure.Delivery;

namespace BookWorm.Ordering.WebHooks.UnitTests.Infrastructure;

public sealed class WebhookDispatcherTests
{
    private static WebhookSubscription CreateSubscription()
    {
        return new(
            "Partner ERP",
            "https://partner.example.com/webhooks",
            new WebhookSecretGenerator().Generate(),
            [WebhookEventTypes.OrderPlaced]
        );
    }

    private static WebhookDelivery CreateDelivery(WebhookSubscription subscription)
    {
        return new(
            subscription.Id,
            "evt_001",
            WebhookEventTypes.OrderPlaced,
            """{"orderId":"123"}"""
        );
    }

    [Test]
    public async Task GivenValidPartnerEndpointReturning200_WhenDispatching_ThenShouldSignHeadersAndSucceed()
    {
        var subscription = CreateSubscription();
        var delivery = CreateDelivery(subscription);
        HttpRequestMessage? capturedRequest = null;

        var handler = new StubHttpMessageHandler(req =>
        {
            capturedRequest = req;
            return new(HttpStatusCode.OK);
        });

        var factory = new Mock<IHttpClientFactory>();
        factory
            .Setup(x => x.CreateClient(WebhookDispatcher.HttpClientName))
            .Returns(new HttpClient(handler));

        var urlValidator = new Mock<IWebhookUrlValidator>();
        urlValidator
            .Setup(x => x.ValidateAsync(subscription.TargetUrl, It.IsAny<CancellationToken>()))
            .ReturnsAsync(WebhookUrlValidationResult.Success());

        var fixedTime = new FakeTimeProvider(new(2026, 12, 29, 10, 0, 0, TimeSpan.Zero));
        var dispatcher = new WebhookDispatcher(
            factory.Object,
            new StandardWebhookSigner(),
            urlValidator.Object,
            fixedTime
        );

        var result = await dispatcher.DispatchAsync(subscription, delivery);

        result.Succeeded.ShouldBeTrue();
        result.StatusCode.ShouldBe(200);
        capturedRequest.ShouldNotBeNull();
        capturedRequest.Headers.GetValues("webhook-id").ShouldBe(["evt_001"]);
        capturedRequest.Headers.GetValues("webhook-timestamp").ShouldContain("1798538400");
        capturedRequest.Headers.GetValues("webhook-signature").First().ShouldStartWith("v1,");
        capturedRequest
            .Headers.GetValues("x-bookworm-event")
            .ShouldBe([WebhookEventTypes.OrderPlaced]);
    }

    [Test]
    public async Task GivenPartnerEndpointReturning503_WhenDispatching_ThenShouldReturnFailureWithStatusCode()
    {
        var subscription = CreateSubscription();
        var delivery = CreateDelivery(subscription);

        var handler = new StubHttpMessageHandler(_ =>
            new(HttpStatusCode.ServiceUnavailable)
            {
                Content = new StringContent("down", Encoding.UTF8),
            }
        );

        var factory = new Mock<IHttpClientFactory>();
        factory
            .Setup(x => x.CreateClient(WebhookDispatcher.HttpClientName))
            .Returns(new HttpClient(handler));

        var urlValidator = new Mock<IWebhookUrlValidator>();
        urlValidator
            .Setup(x => x.ValidateAsync(subscription.TargetUrl, It.IsAny<CancellationToken>()))
            .ReturnsAsync(WebhookUrlValidationResult.Success());

        var dispatcher = new WebhookDispatcher(
            factory.Object,
            new StandardWebhookSigner(),
            urlValidator.Object,
            TimeProvider.System
        );

        var result = await dispatcher.DispatchAsync(subscription, delivery);

        result.Succeeded.ShouldBeFalse();
        result.StatusCode.ShouldBe(503);
        result.Error.ShouldNotBeNullOrWhiteSpace();
    }

    private sealed class StubHttpMessageHandler(
        Func<HttpRequestMessage, HttpResponseMessage> responder
    ) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken
        )
        {
            return Task.FromResult(responder(request));
        }
    }

    private sealed class FakeTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow;
    }
}
