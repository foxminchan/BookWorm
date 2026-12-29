using BookWorm.Ordering.WebHooks.Domain.AggregatesModel.SubscriptionAggregate;
using BookWorm.Ordering.WebHooks.Domain.AggregatesModel.SubscriptionAggregate.Specifications;

namespace BookWorm.Ordering.WebHooks.UnitTests.Domain;

public sealed class WebhookSubscriptionFilterSpecTests
{
    [Test]
    public void GivenPagination_WhenCreatingSpec_ThenShouldApplyPaging()
    {
        // Arrange
        const int pageIndex = 2;
        const int pageSize = 10;

        // Act
        var spec = new WebhookSubscriptionFilterSpec(pageIndex, pageSize);

        // Assert
        spec.AsNoTracking.ShouldBeTrue();
        spec.OrderExpressions.ShouldNotBeEmpty();
        spec.Skip.ShouldBe((pageIndex - 1) * pageSize);
        spec.Take.ShouldBe(pageSize);
    }

    [Test]
    public void GivenSubscriptionId_WhenCreatingSpec_ThenShouldRespectTrackingFlag()
    {
        // Arrange
        var id = WebhookSubscriptionId.From(Guid.CreateVersion7());

        // Act
        var spec = new WebhookSubscriptionFilterSpec(id);
        var trackedSpec = new WebhookSubscriptionFilterSpec(id, asTracking: true);

        // Assert
        spec.WhereExpressions.ShouldNotBeEmpty();
        spec.AsNoTracking.ShouldBeTrue();
        spec.AsTracking.ShouldBeFalse();
        trackedSpec.WhereExpressions.ShouldNotBeEmpty();
        trackedSpec.AsTracking.ShouldBeTrue();
        trackedSpec.AsNoTracking.ShouldBeFalse();
    }
}
