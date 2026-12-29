using BookWorm.Chassis.Data.Specification;
using BookWorm.Chassis.Data.Specification.Builders;

namespace BookWorm.Ordering.WebHooks.Domain.AggregatesModel.SubscriptionAggregate.Specifications;

internal sealed class WebhookSubscriptionFilterSpec : Specification<WebhookSubscription>
{
    public WebhookSubscriptionFilterSpec(int pageIndex, int pageSize)
    {
        Query
            .AsNoTracking()
            .OrderByDescending(x => x.CreatedAt)
            .Skip((pageIndex - 1) * pageSize)
            .Take(pageSize);
    }

    public WebhookSubscriptionFilterSpec(WebhookSubscriptionId id, bool asTracking = false)
    {
        if (asTracking)
        {
            Query.AsTracking().Where(x => x.Id == id);
        }
        else
        {
            Query.AsNoTracking().Where(x => x.Id == id);
        }
    }
}
