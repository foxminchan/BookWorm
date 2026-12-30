using BookWorm.Ordering.WebHooks.Domain.AggregatesModel.DeliveryAggregate;
using BookWorm.Ordering.WebHooks.Domain.AggregatesModel.DeliveryAggregate.Specifications;
using BookWorm.Ordering.WebHooks.Domain.AggregatesModel.SubscriptionAggregate;

namespace BookWorm.Ordering.WebHooks.UnitTests.Domain;

public sealed class WebhookDeliveryFilterSpecTests
{
    [Test]
    public void GivenPaginationWithoutStatus_WhenCreatingSpec_ThenShouldApplyPagingOnly()
    {
        // Arrange
        var subscriptionId = WebhookSubscriptionId.From(Guid.CreateVersion7());
        const int pageIndex = 2;
        const int pageSize = 15;

        // Act
        var spec = new WebhookDeliveryFilterSpec(subscriptionId, null, pageIndex, pageSize);

        // Assert
        spec.AsNoTracking.ShouldBeTrue();
        spec.WhereExpressions.Count().ShouldBe(1);
        spec.OrderExpressions.ShouldNotBeEmpty();
        spec.Skip.ShouldBe((pageIndex - 1) * pageSize);
        spec.Take.ShouldBe(pageSize);
    }

    [Test]
    public void GivenPaginationWithStatus_WhenCreatingSpec_ThenShouldApplyStatusAndPaging()
    {
        // Arrange
        var subscriptionId = WebhookSubscriptionId.From(Guid.CreateVersion7());

        // Act
        var spec = new WebhookDeliveryFilterSpec(
            subscriptionId,
            WebhookDeliveryStatus.Failed,
            1,
            20
        );

        // Assert
        spec.AsNoTracking.ShouldBeTrue();
        spec.WhereExpressions.Count().ShouldBe(2);
        spec.OrderExpressions.ShouldNotBeEmpty();
        spec.Skip.ShouldBe(0);
        spec.Take.ShouldBe(20);
    }

    [Test]
    public void GivenDeliveryId_WhenCreatingSpec_ThenShouldRespectTrackingFlag()
    {
        // Arrange
        var id = WebhookDeliveryId.From(Guid.CreateVersion7());

        // Act
        var spec = new WebhookDeliveryFilterSpec(id);
        var trackedSpec = new WebhookDeliveryFilterSpec(id, true);

        // Assert
        spec.WhereExpressions.ShouldNotBeEmpty();
        spec.AsNoTracking.ShouldBeTrue();
        spec.AsTracking.ShouldBeFalse();
        trackedSpec.WhereExpressions.ShouldNotBeEmpty();
        trackedSpec.AsTracking.ShouldBeTrue();
        trackedSpec.AsNoTracking.ShouldBeFalse();
    }

    [Test]
    public void GivenSubscriptionIdAndEventId_WhenCreatingSpec_ThenShouldFilterNoTracking()
    {
        // Arrange
        var subscriptionId = WebhookSubscriptionId.From(Guid.CreateVersion7());

        // Act
        var spec = new WebhookDeliveryFilterSpec(subscriptionId, "evt_123");

        // Assert
        spec.AsNoTracking.ShouldBeTrue();
        spec.WhereExpressions.ShouldNotBeEmpty();
    }

    [Test]
    public void GivenSubscriptionIdsAndEventId_WhenCreatingSpec_ThenShouldFilterNoTracking()
    {
        // Arrange
        var subscriptionIds = new[]
        {
            WebhookSubscriptionId.From(Guid.CreateVersion7()),
            WebhookSubscriptionId.From(Guid.CreateVersion7()),
        };

        // Act
        var spec = new WebhookDeliveryFilterSpec(subscriptionIds, "evt_123");

        // Assert
        spec.AsNoTracking.ShouldBeTrue();
        spec.WhereExpressions.ShouldNotBeEmpty();
    }

    [Test]
    [Arguments(null, 1)]
    [Arguments(WebhookDeliveryStatus.Failed, 2)]
    public void GivenSubscriptionIdAndOptionalStatus_WhenCreatingCountSpec_ThenShouldApplyFilters(
        WebhookDeliveryStatus? status,
        int expectedWhereCount
    )
    {
        // Arrange
        var subscriptionId = WebhookSubscriptionId.From(Guid.CreateVersion7());

        // Act
        var spec = new WebhookDeliveryFilterSpec(subscriptionId, status);

        // Assert
        spec.AsNoTracking.ShouldBeTrue();
        spec.WhereExpressions.Count().ShouldBe(expectedWhereCount);
    }
}
