using BookWorm.Chassis.Data.Specification;
using BookWorm.Chassis.Data.Specification.Builders;

namespace BookWorm.Catalog.Domain.AggregatesModel.BookAggregate.Specifications;

internal sealed class BookAuthorFilterSpec : Specification<Author>
{
    public BookAuthorFilterSpec(Guid id)
    {
        var authorId = AuthorId.From(id);
        Query.AsNoTracking().Where(x => x.BookAuthors.Any(y => y.AuthorId == authorId));
    }
}
