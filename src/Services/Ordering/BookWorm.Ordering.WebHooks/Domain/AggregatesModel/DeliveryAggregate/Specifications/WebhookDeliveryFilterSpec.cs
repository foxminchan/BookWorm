using BookWorm.Chassis.Data.Specification;
using BookWorm.Chassis.Data.Specification.Builders;

namespace BookWorm.Ordering.WebHooks.Domain.AggregatesModel.DeliveryAggregate.Specifications;

internal sealed class WebhookDeliveryFilterSpec : Specification<WebhookDelivery>
{
    public WebhookDeliveryFilterSpec(
        WebhookSubscriptionId subscriptionId,
        WebhookDeliveryStatus? status,
        int pageIndex,
        int pageSize
    )
    {
        Query.AsNoTracking().Where(x => x.SubscriptionId == subscriptionId);

        if (status is not null)
        {
            Query.Where(x => x.Status == status.Value);
        }

        Query.OrderByDescending(x => x.CreatedAt).Skip((pageIndex - 1) * pageSize).Take(pageSize);
    }

    public WebhookDeliveryFilterSpec(WebhookDeliveryId id, bool asTracking = false)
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

    public WebhookDeliveryFilterSpec(WebhookSubscriptionId subscriptionId, string eventId)
    {
        Query.AsNoTracking().Where(d => d.SubscriptionId == subscriptionId && d.EventId == eventId);
    }

    public WebhookDeliveryFilterSpec(
        IReadOnlyCollection<WebhookSubscriptionId> subscriptionIds,
        string eventId
    )
    {
        Query
            .AsNoTracking()
            .Where(d => d.EventId == eventId && subscriptionIds.Contains(d.SubscriptionId));
    }

    public WebhookDeliveryFilterSpec(
        WebhookSubscriptionId subscriptionId,
        WebhookDeliveryStatus? status
    )
    {
        Query.AsNoTracking().Where(d => d.SubscriptionId == subscriptionId);

        if (status is not null)
        {
            Query.Where(d => d.Status == status.Value);
        }
    }
}
