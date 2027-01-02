using BookWorm.Chassis.Data.Specification;
using BookWorm.Chassis.Data.Specification.Builders;

namespace BookWorm.Rating.Domain.AggregatesModel.FeedbackAggregate.Specifications;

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

    public FeedbackFilterSpec(Guid bookId, ModerationStatus? moderationStatus = null)
    {
        var typedBookId = BookId.From(bookId);
        if (moderationStatus.HasValue)
        {
            var status = moderationStatus.Value;
            if (status == ModerationStatus.Approved)
            {
                Query
                    .AsNoTracking()
                    .Where(f =>
                        f.BookId == typedBookId
                        && EF.Functions.CoalesceUndefined(
                            f.ModerationStatus,
                            ModerationStatus.Approved
                        ) == ModerationStatus.Approved
                    );
            }
            else
            {
                Query
                    .AsNoTracking()
                    .Where(f => f.BookId == typedBookId && f.ModerationStatus == status);
            }
        }
        else
        {
            Query.AsNoTracking().Where(f => f.BookId == typedBookId);
        }
    }

    public FeedbackFilterSpec(
        Guid bookId,
        string? orderBy,
        bool isDescending,
        ModerationStatus? moderationStatus = null
    )
        : this(bookId, moderationStatus)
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
        int pageSize,
        ModerationStatus? moderationStatus = null
    )
        : this(bookId, orderBy, isDescending, moderationStatus)
    {
        Query.ApplyPaging(pageIndex, pageSize);
    }

    public FeedbackFilterSpec(ModerationStatus moderationStatus)
    {
        if (moderationStatus == ModerationStatus.Approved)
        {
            Query
                .AsNoTracking()
                .Where(f =>
                    EF.Functions.CoalesceUndefined(f.ModerationStatus, ModerationStatus.Approved)
                    == ModerationStatus.Approved
                );
        }
        else
        {
            Query.AsNoTracking().Where(f => f.ModerationStatus == moderationStatus);
        }
    }

    public FeedbackFilterSpec(
        ModerationStatus moderationStatus,
        int pageIndex,
        int pageSize,
        string? orderBy = nameof(Feedback.CreatedAt),
        bool isDescending = true
    )
        : this(moderationStatus)
    {
        if (!string.IsNullOrWhiteSpace(orderBy))
        {
            Query.ApplyOrdering(orderBy, isDescending);
        }

        Query.ApplyPaging(pageIndex, pageSize);
    }

    public FeedbackFilterSpec(ModerationStatus moderationStatus, Guid? cursorId, int pageSize)
        : this(moderationStatus)
    {
        if (cursorId.HasValue)
        {
            var typedId = FeedbackId.From(cursorId.Value);
            Query.Where(f => f.Id.Value < typedId.Value);
        }

        Query.OrderByDescending(f => f.Id).ApplyPaging(Pagination.DefaultPageIndex, pageSize);
    }
}
