namespace BookWorm.Rating.Domain.Events;

internal sealed class FeedbackRevertedEvent(Guid bookId) : DomainEvent
{
    public Guid BookId { get; init; } = bookId;
}
