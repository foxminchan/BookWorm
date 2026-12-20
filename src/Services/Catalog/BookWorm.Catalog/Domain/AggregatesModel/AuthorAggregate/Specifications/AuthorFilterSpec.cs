using BookWorm.Chassis.Data.Specification;
using BookWorm.Chassis.Data.Specification.Builders;

namespace BookWorm.Catalog.Domain.AggregatesModel.AuthorAggregate.Specifications;

internal sealed class AuthorFilterSpec : Specification<Author>
{
    public AuthorFilterSpec(int take = Pagination.DefaultQueryLimit)
    {
        Query.AsNoTracking().OrderBy(a => a.Name).ThenBy(a => a.Id).Take(take);
    }
}
