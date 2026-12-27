namespace BookWorm.Rating.Infrastructure.Moderation;

internal sealed record ReviewModerationResult(ModerationStatus Status, string? Reason);
