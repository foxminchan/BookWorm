using FeedbackEntity = BookWorm.Rating.Domain.AggregatesModel.FeedbackAggregate.Feedback;

namespace BookWorm.Rating.Features;

internal static class DomainToDtoMapper
{
    extension(FeedbackEntity feedback)
    {
        private FeedbackDto ToFeedbackDto()
        {
            return new(
                (Guid)feedback.Id,
                feedback.FirstName,
                feedback.LastName,
                feedback.Comment,
                feedback.Rating,
                (Guid)feedback.BookId,
                feedback.IsVerifiedPurchase,
                feedback.ModerationStatus,
                feedback.ModerationReason
            );
        }
    }

    extension(IEnumerable<FeedbackEntity> feedbacks)
    {
        public IReadOnlyList<FeedbackDto> ToFeedbackDtos()
        {
            return [.. feedbacks.Select(ToFeedbackDto)];
        }
    }

    extension(FeedbackSummary summary)
    {
        private FeedbackDto ToFeedbackDto()
        {
            return new(
                summary.Id,
                summary.FirstName,
                summary.LastName,
                summary.Comment,
                summary.Rating,
                summary.BookId,
                summary.IsVerifiedPurchase,
                summary.ModerationStatus,
                summary.ModerationReason
            );
        }
    }

    extension(IEnumerable<FeedbackSummary> summaries)
    {
        public IReadOnlyList<FeedbackDto> ToFeedbackDtos()
        {
            return [.. summaries.Select(ToFeedbackDto)];
        }
    }
}
