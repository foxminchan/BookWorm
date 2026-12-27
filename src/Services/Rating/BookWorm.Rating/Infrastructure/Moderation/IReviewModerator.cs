namespace BookWorm.Rating.Infrastructure.Moderation;

internal interface IReviewModerator
{
    Task<ReviewModerationResult> ModerateAsync(
        string? comment,
        int rating,
        CancellationToken cancellationToken = default
    );
}
