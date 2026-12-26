namespace BookWorm.Rating.Features;

internal static class DomainToDtoMapper
{
    extension(Feedback feedback)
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
                feedback.IsVerifiedPurchase
            );
        }
    }

    extension(IEnumerable<Feedback> feedbacks)
    {
        public IReadOnlyList<FeedbackDto> ToFeedbackDtos()
        {
            return [.. feedbacks.Select(ToFeedbackDto)];
        }
    }
}
