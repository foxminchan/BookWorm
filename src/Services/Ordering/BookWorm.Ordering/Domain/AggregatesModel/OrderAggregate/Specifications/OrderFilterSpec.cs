using BookWorm.Chassis.Data.Specification;
using BookWorm.Chassis.Data.Specification.Builders;

namespace BookWorm.Ordering.Domain.AggregatesModel.OrderAggregate.Specifications;

public sealed class OrderFilterSpec : Specification<Order>
{
    public OrderFilterSpec(int pageIndex, int pageSize, Status? status = null, Guid? buyerId = null)
        : this(status, buyerId)
    {
        Query
            .OrderByDescending(x => x.CreatedAt)
            .ThenByDescending(x => x.Id)
            .ApplyPaging(pageIndex, pageSize);
    }

    public OrderFilterSpec(
        Status? status = null,
        Guid? buyerId = null,
        bool ignoreQueryFilters = false
    )
    {
        Query.AsNoTracking();

        if (ignoreQueryFilters)
        {
            Query.IgnoreQueryFilters();
        }

        if (buyerId.HasValue)
        {
            var typedBuyerId = BuyerId.From(buyerId.Value);
            Query.Where(x => x.BuyerId == typedBuyerId);
        }

        if (status.HasValue)
        {
            Query.Where(x => x.Status == status.Value);
        }
    }

    public OrderFilterSpec(Status? status, Guid? buyerId, DateTime? fromDate, DateTime? toDate)
        : this(status, buyerId)
    {
        if (fromDate.HasValue)
        {
            Query.Where(x => x.CreatedAt >= fromDate.Value);
        }

        if (toDate.HasValue)
        {
            Query.Where(x => x.CreatedAt < toDate.Value);
        }

        Query.OrderByDescending(x => x.CreatedAt).ThenByDescending(x => x.Id);
    }

    public OrderFilterSpec(Guid orderId, bool asTracking = false)
    {
        var typedOrderId = OrderId.From(orderId);

        if (asTracking)
        {
            Query.AsTracking();
        }
        else
        {
            Query.AsNoTracking();
        }

        Query.Include(x => x.OrderItems).Where(x => x.Id == typedOrderId);
    }

    public OrderFilterSpec(Guid orderId, Status orderStatus)
    {
        var typedOrderId = OrderId.From(orderId);
        Query
            .AsTracking()
            .Include(x => x.OrderItems)
            .Where(x => x.Id == typedOrderId && x.Status == orderStatus);
    }

    public OrderFilterSpec(Guid orderId, Guid buyerId, bool asTracking = false)
    {
        var typedOrderId = OrderId.From(orderId);
        var typedBuyerId = BuyerId.From(buyerId);

        if (asTracking)
        {
            Query.AsTracking();
        }
        else
        {
            Query.AsNoTracking();
        }

        Query
            .Include(x => x.OrderItems)
            .Where(x => x.Id == typedOrderId && x.BuyerId == typedBuyerId);
    }
}
