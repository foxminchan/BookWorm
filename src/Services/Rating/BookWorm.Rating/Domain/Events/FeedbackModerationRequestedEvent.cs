namespace BookWorm.Rating.Domain.Events;

internal sealed class FeedbackModerationRequestedEvent(Guid bookId, Guid feedbackId) : DomainEvent
{
    public Guid BookId { get; init; } = bookId;
    public Guid FeedbackId { get; init; } = feedbackId;
}
