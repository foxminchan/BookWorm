using BookWorm.Chassis.Data.Specification;
using BookWorm.Chassis.Data.Specification.Builders;

namespace BookWorm.Ordering.WebHooks.Domain.AggregatesModel.SubscriptionAggregate.Specifications;

internal sealed class ActiveSubscriptionsByEventTypeSpec : Specification<WebhookSubscription>
{
    public ActiveSubscriptionsByEventTypeSpec(string eventType)
    {
        var normalized = eventType.Trim().ToLowerInvariant();
        Query.AsNoTracking().Where(x => x.IsActive && x.EventTypes.Contains(normalized));
    }
}
