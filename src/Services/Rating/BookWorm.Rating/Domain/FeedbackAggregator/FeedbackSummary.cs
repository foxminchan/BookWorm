namespace BookWorm.Rating.Domain.FeedbackAggregator;

public sealed record FeedbackSummary(
    Guid Id,
    string? FirstName,
    string? LastName,
    string? Comment,
    int Rating,
    Guid BookId,
    bool IsVerifiedPurchase = false,
    ModerationStatus ModerationStatus = ModerationStatus.Approved,
    string? ModerationReason = null
);
