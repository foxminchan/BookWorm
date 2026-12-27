using BookWorm.Chassis.Data.Specification;
using BookWorm.Chassis.Data.Specification.Builders;

namespace BookWorm.Ordering.Domain.AggregatesModel.BuyerAggregate.Specifications;

public sealed class BuyerFilterSpec : Specification<Buyer>
{
    public BuyerFilterSpec(int pageIndex, int pageSize)
    {
        Query.AsNoTracking().OrderBy(x => x.Id).Skip((pageIndex - 1) * pageSize).Take(pageSize);
    }

    public BuyerFilterSpec(BuyerId id, bool asTracking = false)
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
