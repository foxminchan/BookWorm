using BookWorm.Chassis.Data.Specification;
using BookWorm.Chassis.Data.Specification.Builders;

namespace BookWorm.Catalog.Domain.AggregatesModel.CategoryAggregate.Specifications;

internal sealed class CategoryFilterSpec : Specification<Category>
{
    public CategoryFilterSpec(int take = Pagination.DefaultQueryLimit)
    {
        Query.AsNoTracking().OrderBy(c => c.Name).ThenBy(c => c.Id).Take(take);
    }
}
