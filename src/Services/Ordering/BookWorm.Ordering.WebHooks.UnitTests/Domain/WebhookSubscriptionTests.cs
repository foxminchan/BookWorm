using System.Globalization;
using BookWorm.Ordering.WebHooks.Domain.AggregatesModel.SubscriptionAggregate;
using BookWorm.Ordering.WebHooks.Domain.Events;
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
        subscription.TargetUrl.ShouldBe(WebhookUrl.From("https://partner.example.com/webhooks"));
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

        subscription.SigningSecret.ShouldBe(SigningSecret.From("whsec_new"));
        subscription.PreviousSigningSecret.ShouldBe(SigningSecret.From("whsec_old"));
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

        subscription.SigningSecret.ShouldBe(SigningSecret.From("whsec_new"));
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

    [Test]
    public void GivenTerminalFailuresBelowThreshold_WhenRecording_ThenShouldIncrementWithoutDisabling()
    {
        var subscription = new WebhookSubscription(
            "Partner ERP",
            "https://partner.example.com/webhooks",
            "whsec_abc123",
            [WebhookEventTypes.OrderPlaced]
        );

        var disabled = subscription.RecordTerminalDeliveryFailure(3, "HTTP 410 Gone");

        disabled.ShouldBeFalse();
        subscription.IsActive.ShouldBeTrue();
        subscription.ConsecutiveFailureCount.ShouldBe(1);
        subscription.DisabledReason.ShouldBeNull();
        subscription.DomainEvents.ShouldBeEmpty();
    }

    [Test]
    public void GivenTerminalFailuresReachingThreshold_WhenRecording_ThenShouldDisableAndRaiseDomainEvent()
    {
        var subscription = new WebhookSubscription(
            "Partner ERP",
            "https://partner.example.com/webhooks",
            "whsec_abc123",
            [WebhookEventTypes.OrderPlaced]
        );

        subscription.RecordTerminalDeliveryFailure(2, "HTTP 404").ShouldBeFalse();
        var disabled = subscription.RecordTerminalDeliveryFailure(2, "HTTP 410 Gone");

        disabled.ShouldBeTrue();
        subscription.IsActive.ShouldBeFalse();
        subscription.ConsecutiveFailureCount.ShouldBe(2);
        subscription.DisabledReason.ShouldBe("HTTP 410 Gone");
        var domainEvent = subscription
            .DomainEvents.Single()
            .ShouldBeOfType<WebhookSubscriptionAutoDisabledDomainEvent>();
        domainEvent.SubscriptionId.ShouldBe(subscription.Id);
        domainEvent.TargetUrl.ShouldBe(subscription.TargetUrl.Value);
        domainEvent.ConsecutiveFailureCount.ShouldBe(2);
        domainEvent.Reason.ShouldBe("HTTP 410 Gone");
    }

    [Test]
    public void GivenAlreadyDisabledSubscription_WhenRecordingTerminalFailure_ThenShouldBeIdempotent()
    {
        var subscription = new WebhookSubscription(
            "Partner ERP",
            "https://partner.example.com/webhooks",
            "whsec_abc123",
            [WebhookEventTypes.OrderPlaced]
        );

        subscription.RecordTerminalDeliveryFailure(1, "HTTP 410 Gone").ShouldBeTrue();
        subscription.ClearDomainEvents();

        var disabledAgain = subscription.RecordTerminalDeliveryFailure(1, "HTTP 500");

        disabledAgain.ShouldBeFalse();
        subscription.IsActive.ShouldBeFalse();
        subscription.DisabledReason.ShouldBe("HTTP 410 Gone");
        subscription.DomainEvents.ShouldBeEmpty();
    }

    [Test]
    public void GivenPreviousFailures_WhenRecordingDeliverySuccess_ThenShouldResetCounter()
    {
        var subscription = new WebhookSubscription(
            "Partner ERP",
            "https://partner.example.com/webhooks",
            "whsec_abc123",
            [WebhookEventTypes.OrderPlaced]
        );

        subscription.RecordTerminalDeliveryFailure(5, "HTTP 404");
        subscription.RecordTerminalDeliveryFailure(5, "HTTP 404");
        subscription.ConsecutiveFailureCount.ShouldBe(2);

        subscription.RecordDeliverySuccess();

        subscription.ConsecutiveFailureCount.ShouldBe(0);
        subscription.IsActive.ShouldBeTrue();
    }

    [Test]
    public void GivenDisabledSubscription_WhenReEnablingViaUpdate_ThenShouldResetCountAndClearReason()
    {
        var subscription = new WebhookSubscription(
            "Partner ERP",
            "https://partner.example.com/webhooks",
            "whsec_abc123",
            [WebhookEventTypes.OrderPlaced]
        );

        subscription.RecordTerminalDeliveryFailure(1, "HTTP 410 Gone");
        subscription.IsActive.ShouldBeFalse();

        subscription.Update(
            "Partner ERP",
            "https://partner.example.com/webhooks",
            [WebhookEventTypes.OrderPlaced],
            true
        );

        subscription.IsActive.ShouldBeTrue();
        subscription.ConsecutiveFailureCount.ShouldBe(0);
        subscription.DisabledReason.ShouldBeNull();
    }

    [Test]
    public void GivenWhitespacePaddedUrlAndSecret_WhenCreatingOrUpdating_ThenShouldTrimValues()
    {
        var subscription = new WebhookSubscription(
            "Partner ERP",
            "  https://partner.example.com/webhooks  ",
            "  whsec_abc123  ",
            [WebhookEventTypes.OrderPlaced]
        );

        subscription.TargetUrl.Value.ShouldBe("https://partner.example.com/webhooks");
        subscription.SigningSecret.Value.ShouldBe("whsec_abc123");

        subscription.Update(
            "Partner ERP",
            "  https://partner.example.com/v2  ",
            [WebhookEventTypes.OrderPlaced],
            true
        );
        subscription.TargetUrl.Value.ShouldBe("https://partner.example.com/v2");

        subscription.RotateSecret("  whsec_rotated  ", TimeSpan.Zero, DateTime.UtcNow);
        subscription.SigningSecret.Value.ShouldBe("whsec_rotated");
        subscription.SigningSecret.ToString(CultureInfo.InvariantCulture).ShouldBe("***");
    }

    [Test]
    public void GivenBlankUrlOrSecret_WhenCreatingOrMutating_ThenShouldThrowDomainException()
    {
        Should.Throw<WebHooksDomainException>(() => WebhookUrl.From("   "));
        Should.Throw<WebHooksDomainException>(() => SigningSecret.From("   "));
        Should.Throw<WebHooksDomainException>(() =>
            new WebhookSubscription(
                "Partner ERP",
                "   ",
                "whsec_abc123",
                [WebhookEventTypes.OrderPlaced]
            )
        );
        Should.Throw<WebHooksDomainException>(() =>
            new WebhookSubscription(
                "Partner ERP",
                "https://partner.example.com/webhooks",
                "   ",
                [WebhookEventTypes.OrderPlaced]
            )
        );
    }
}
