using BookWorm.Chassis.Data.Specification;
using BookWorm.Chassis.Data.Specification.Builders;

namespace BookWorm.Catalog.Domain.AggregatesModel.BookAggregate.Specifications;

internal sealed class BookAuthorFilterSpec : Specification<Author>
{
    public BookAuthorFilterSpec(Guid id)
    {
        var authorId = AuthorId.From(id);
        Query
            .AsNoTracking()
            .IgnoreQueryFilters()
            .Where(x => x.Id == authorId && x.BookAuthors.Any());
    }
}
