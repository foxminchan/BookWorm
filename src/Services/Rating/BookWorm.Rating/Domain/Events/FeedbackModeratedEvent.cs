namespace BookWorm.Rating.Domain.Events;

internal sealed class FeedbackModeratedEvent(Guid bookId, Guid feedbackId) : DomainEvent
{
    public Guid BookId { get; init; } = bookId;
    public Guid FeedbackId { get; init; } = feedbackId;
}
