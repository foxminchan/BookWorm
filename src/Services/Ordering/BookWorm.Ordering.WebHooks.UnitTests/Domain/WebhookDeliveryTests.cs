using BookWorm.Ordering.WebHooks.Domain.AggregatesModel.DeliveryAggregate;
using BookWorm.Ordering.WebHooks.Domain.AggregatesModel.SubscriptionAggregate;
using BookWorm.Ordering.WebHooks.Domain.Exceptions;

namespace BookWorm.Ordering.WebHooks.UnitTests.Domain;

public sealed class WebhookDeliveryTests
{
    [Test]
    public void GivenNewDelivery_WhenMarkingFailedThenSucceeded_ThenShouldTrackAttemptsAndTimestamps()
    {
        var delivery = new WebhookDelivery(
            WebhookSubscriptionId.From(Guid.CreateVersion7()),
            "evt-123",
            WebhookEventTypes.OrderPlaced,
            "{}"
        );

        delivery.Status.ShouldBe(WebhookDeliveryStatus.Pending);
        delivery.AttemptCount.ShouldBe(0);

        delivery.MarkAttemptFailed(503, "Service Unavailable");
        delivery.Status.ShouldBe(WebhookDeliveryStatus.Failed);
        delivery.AttemptCount.ShouldBe(1);
        delivery.LastResponseStatusCode.ShouldBe(503);
        delivery.LastError.ShouldBe("Service Unavailable");

        var deliveredAt = new DateTime(2026, 12, 29, 10, 5, 0, DateTimeKind.Utc);
        delivery.MarkSucceeded(200, deliveredAt);
        delivery.Status.ShouldBe(WebhookDeliveryStatus.Succeeded);
        delivery.AttemptCount.ShouldBe(2);
        delivery.LastResponseStatusCode.ShouldBe(200);
        delivery.LastError.ShouldBeNull();
        delivery.DeliveredAt.ShouldBe(deliveredAt);
    }

    [Test]
    public void GivenDeadLetteredDelivery_WhenResettingForReplay_ThenShouldSetStatusToPending()
    {
        var delivery = new WebhookDelivery(
            WebhookSubscriptionId.From(Guid.CreateVersion7()),
            "evt-123",
            WebhookEventTypes.OrderPlaced,
            "{}"
        );

        delivery.MarkDeadLettered(500, "Internal Server Error");
        delivery.Status.ShouldBe(WebhookDeliveryStatus.DeadLettered);

        delivery.ResetForReplay();
        delivery.Status.ShouldBe(WebhookDeliveryStatus.Pending);
        delivery.LastError.ShouldBeNull();
        delivery.DeliveredAt.ShouldBeNull();
    }

    [Test]
    public void GivenSucceededOrPendingDelivery_WhenResettingForReplay_ThenShouldThrowDomainException()
    {
        var pending = new WebhookDelivery(
            WebhookSubscriptionId.From(Guid.CreateVersion7()),
            "evt-123",
            WebhookEventTypes.OrderPlaced,
            "{}"
        );
        Should.Throw<WebHooksDomainException>(pending.ResetForReplay);

        pending.MarkSucceeded(200, new(2026, 12, 29, 10, 5, 0, DateTimeKind.Utc));
        Should.Throw<WebHooksDomainException>(pending.ResetForReplay);
    }

    [Test]
    public void GivenEmptyOrLongErrors_WhenMarkingFailed_ThenShouldNormalizeAndTruncate()
    {
        var delivery = new WebhookDelivery(
            WebhookSubscriptionId.From(Guid.CreateVersion7()),
            "evt-123",
            WebhookEventTypes.OrderPlaced,
            "{}"
        );

        delivery.MarkAttemptFailed(500, "   ");
        delivery.LastError.ShouldBeNull();

        var longError = new string('x', 1200);
        delivery.MarkAttemptFailed(500, longError);
        delivery.LastError.ShouldNotBeNull();
        delivery.LastError.Length.ShouldBe(1000);
    }

    [Test]
    public void GivenInvalidRequiredArguments_WhenCreatingDelivery_ThenShouldThrowDomainException()
    {
        var subscriptionId = WebhookSubscriptionId.From(Guid.CreateVersion7());

        Should.Throw<WebHooksDomainException>(() =>
            new WebhookDelivery(subscriptionId, " ", WebhookEventTypes.OrderPlaced, "{}")
        );
        Should.Throw<WebHooksDomainException>(() =>
            new WebhookDelivery(subscriptionId, "evt-1", " ", "{}")
        );
        Should.Throw<WebHooksDomainException>(() =>
            new WebhookDelivery(subscriptionId, "evt-1", WebhookEventTypes.OrderPlaced, " ")
        );
    }
}
