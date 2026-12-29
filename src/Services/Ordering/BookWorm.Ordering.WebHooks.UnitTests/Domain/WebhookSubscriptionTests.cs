using BookWorm.Ordering.WebHooks.Domain.AggregatesModel.SubscriptionAggregate;
using BookWorm.Ordering.WebHooks.Domain.Exceptions;

namespace BookWorm.Ordering.WebHooks.UnitTests.Domain;

public sealed class WebhookSubscriptionTests
{
    [Test]
    public void GivenValidParameters_WhenCreatingSubscription_ThenShouldNormalizeEventTypes()
    {
        var subscription = new WebhookSubscription(
            "Partner ERP",
            "https://partner.example.com/webhooks",
            "whsec_abc123",
            [" ORDER.PLACED ", "order.placed", "ORDER.COMPLETED"]
        );

        subscription.Name.ShouldBe("Partner ERP");
        subscription.TargetUrl.ShouldBe("https://partner.example.com/webhooks");
        subscription.IsActive.ShouldBeTrue();
        subscription.EventTypes.ShouldBe([
            WebhookEventTypes.OrderPlaced,
            WebhookEventTypes.OrderCompleted,
        ]);
        subscription.SubscribesTo("ORDER.PLACED").ShouldBeTrue();
        subscription.SubscribesTo(WebhookEventTypes.OrderCancelled).ShouldBeFalse();
    }

    [Test]
    public void GivenUnsupportedEventType_WhenCreatingSubscription_ThenShouldThrowDomainException()
    {
        Should.Throw<WebHooksDomainException>(() =>
            new WebhookSubscription(
                "Partner ERP",
                "https://partner.example.com/webhooks",
                "whsec_abc123",
                ["order.unknown"]
            )
        );
    }

    [Test]
    public void GivenEmptyEventTypes_WhenCreatingSubscription_ThenShouldThrowDomainException()
    {
        Should.Throw<WebHooksDomainException>(() =>
            new WebhookSubscription(
                "Partner ERP",
                "https://partner.example.com/webhooks",
                "whsec_abc123",
                []
            )
        );
    }

    [Test]
    public void GivenGracePeriod_WhenRotatingSecret_ThenShouldKeepPreviousSecretUntilExpiry()
    {
        var utcNow = new DateTime(2026, 12, 29, 10, 0, 0, DateTimeKind.Utc);
        var subscription = new WebhookSubscription(
            "Partner ERP",
            "https://partner.example.com/webhooks",
            "whsec_old",
            [WebhookEventTypes.OrderPlaced]
        );

        subscription.RotateSecret("whsec_new", TimeSpan.FromHours(24), utcNow);

        subscription.SigningSecret.ShouldBe("whsec_new");
        subscription.PreviousSigningSecret.ShouldBe("whsec_old");
        subscription.PreviousSecretExpiresAt.ShouldBe(utcNow.AddHours(24));

        var duringGrace = subscription.GetActiveSigningSecrets(utcNow.AddHours(1));
        duringGrace.ShouldBe(["whsec_new", "whsec_old"]);

        var afterGrace = subscription.GetActiveSigningSecrets(utcNow.AddHours(25));
        afterGrace.ShouldBe(["whsec_new"]);
    }

    [Test]
    public void GivenZeroGracePeriod_WhenRotatingSecret_ThenShouldClearPreviousSecretImmediately()
    {
        var utcNow = new DateTime(2026, 12, 29, 10, 0, 0, DateTimeKind.Utc);
        var subscription = new WebhookSubscription(
            "Partner ERP",
            "https://partner.example.com/webhooks",
            "whsec_old",
            [WebhookEventTypes.OrderPlaced]
        );

        subscription.RotateSecret("whsec_new", TimeSpan.Zero, utcNow);

        subscription.SigningSecret.ShouldBe("whsec_new");
        subscription.PreviousSigningSecret.ShouldBeNull();
        subscription.PreviousSecretExpiresAt.ShouldBeNull();
        subscription.GetActiveSigningSecrets(utcNow).ShouldBe(["whsec_new"]);
    }

    [Test]
    public void GivenBlankEventType_WhenCheckingSubscribesTo_ThenShouldReturnFalse()
    {
        var subscription = new WebhookSubscription(
            "Partner ERP",
            "https://partner.example.com/webhooks",
            "whsec_abc123",
            [WebhookEventTypes.OrderPlaced]
        );

        subscription.SubscribesTo(string.Empty).ShouldBeFalse();
        subscription.SubscribesTo("   ").ShouldBeFalse();
    }

    [Test]
    public void GivenBlankRequiredField_WhenCreatingSubscription_ThenShouldThrowDomainException()
    {
        Should.Throw<WebHooksDomainException>(() =>
            new WebhookSubscription(
                " ",
                "https://partner.example.com/webhooks",
                "whsec_abc123",
                [WebhookEventTypes.OrderPlaced]
            )
        );
    }
}
