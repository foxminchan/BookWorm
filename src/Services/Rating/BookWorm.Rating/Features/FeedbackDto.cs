namespace BookWorm.Rating.Features;

internal static class FeedbackConstants
{
    public const string Tag = nameof(Feedback);
    public const string Route = "";
    public const string ItemRoute = "/{id}";
    public const string SummarizeRoute = "/{id}/summarize";
}

internal sealed record FeedbackDto(
    Guid Id,
    string? FirstName,
    string? LastName,
    string? Comment,
    int Rating,
    Guid BookId,
    bool IsVerifiedPurchase = false
);
