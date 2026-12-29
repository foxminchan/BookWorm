using BookWorm.Ordering.WebHooks.Domain.AggregatesModel.DeliveryAggregate;
using BookWorm.Ordering.WebHooks.Domain.AggregatesModel.SubscriptionAggregate;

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
    }
}
