namespace BookWorm.Rating.Features;

internal sealed record FeedbackDto(
    Guid Id,
    string? FirstName,
    string? LastName,
    string? Comment,
    int Rating,
    Guid BookId
);
