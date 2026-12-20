using BookWorm.Chassis.Data.Specification;
using BookWorm.Chassis.Data.Specification.Builders;

namespace BookWorm.Catalog.Domain.AggregatesModel.PublisherAggregate.Specifications;

internal sealed class PublisherFilterSpec : Specification<Publisher>
{
    public PublisherFilterSpec(int take = Pagination.DefaultQueryLimit)
    {
        Query.AsNoTracking().OrderBy(p => p.Name).ThenBy(p => p.Id).Take(take);
    }
}
