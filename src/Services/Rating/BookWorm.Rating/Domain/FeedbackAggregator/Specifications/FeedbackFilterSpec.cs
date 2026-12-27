using BookWorm.Chassis.Data.Specification;
using BookWorm.Chassis.Data.Specification.Builders;

namespace BookWorm.Rating.Domain.FeedbackAggregator.Specifications;

internal sealed class FeedbackFilterSpec : Specification<Feedback>
{
    public FeedbackFilterSpec(FeedbackId id, bool asTracking = true)
    {
        if (asTracking)
        {
            Query.AsTracking().Where(f => f.Id == id);
        }
        else
        {
            Query.AsNoTracking().Where(f => f.Id == id);
        }
    }

    public FeedbackFilterSpec(Guid bookId)
    {
        var typedBookId = BookId.From(bookId);
        Query.AsNoTracking().Where(f => f.BookId == typedBookId);
    }

    public FeedbackFilterSpec(Guid bookId, string? orderBy, bool isDescending)
        : this(bookId)
    {
        if (!string.IsNullOrWhiteSpace(orderBy))
        {
            Query.ApplyOrdering(orderBy, isDescending);
        }
    }

    public FeedbackFilterSpec(
        Guid bookId,
        string? orderBy,
        bool isDescending,
        int pageIndex,
        int pageSize
    )
        : this(bookId, orderBy, isDescending)
    {
        Query.ApplyPaging(pageIndex, pageSize);
    }
}
