using BookWorm.Rating.Domain.Events;
using BookWorm.Rating.Domain.Exceptions;

namespace BookWorm.Rating.Domain.FeedbackAggregator;

public sealed class Feedback() : AuditableEntity<FeedbackId>, IAggregateRoot
{
    public Feedback(
        BookId bookId,
        string? firstName,
        string? lastName,
        string? comment,
        int rating,
        UserId? userId = null,
        bool isVerifiedPurchase = false
    )
        : this()
    {
        Id = FeedbackId.From(Guid.CreateVersion7());
        BookId = bookId;
        UserId = userId;
        FirstName = firstName;
        LastName = lastName;
        Comment = comment;
        Rating = rating is < 0 or > 5
            ? throw new RatingDomainException("Rating must be between 0 and 5.")
            : rating;
        IsVerifiedPurchase = isVerifiedPurchase;
        RegisterDomainEvent(new FeedbackCreatedEvent((Guid)BookId, Rating, (Guid)Id));
    }

    public BookId BookId { get; }
    public UserId? UserId { get; private set; }
    public string? FirstName { get; private set; }
    public string? LastName { get; private set; }
    public string? Comment { get; private set; }
    public int Rating { get; }
    public bool IsVerifiedPurchase { get; private set; }

    /// <summary>
    ///     Marks the feedback for removal and raises a domain event to notify that the feedback has been deleted.
    /// </summary>
    /// <returns>The current instance of <see cref="Feedback" /> after registering the deletion event.</returns>
    public Feedback Remove()
    {
        RegisterDomainEvent(new FeedbackDeletedEvent((Guid)BookId, Rating, (Guid)Id));
        return this;
    }

    /// <summary>
    ///     Marks the feedback as reverted due to a downstream failure and raises a domain event.
    /// </summary>
    /// <returns>The current instance of <see cref="Feedback" /> after registering the revert event.</returns>
    public Feedback Revert()
    {
        RegisterDomainEvent(new FeedbackRevertedEvent((Guid)BookId));
        return this;
    }
}
