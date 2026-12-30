namespace BookWorm.Rating.Infrastructure.Summarizer.Models;

internal sealed record FeedbackReview(Guid Id, string? Comment, int Rating, Guid BookId);
