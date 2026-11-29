using System.Security.Cryptography;
using System.Text;
using BookWorm.Rating.Domain.Events;
using BookWorm.Rating.Domain.Exceptions;

namespace BookWorm.Rating.Domain.FeedbackAggregator;

public sealed class Feedback() : AuditableEntity<FeedbackId>, IAggregateRoot
{
    public Feedback(
        Guid bookId,
        string? firstName,
        string? lastName,
        string? comment,
        int rating,
        string? userId = null
    )
        : this()
    {
        UserId = string.IsNullOrWhiteSpace(userId) ? null : userId;
        Id = FeedbackId.From(
            UserId is not null
                ? CreateDeterministicFeedbackId(bookId, UserId)
                : Guid.CreateVersion7()
        );
        BookId = bookId;
        FirstName = firstName;
        LastName = lastName;
        Comment = comment;
        Rating = rating is < 0 or > 5
            ? throw new RatingDomainException("Rating must be between 0 and 5.")
            : rating;
        RegisterDomainEvent(new FeedbackCreatedEvent(BookId, Rating, (Guid)Id));
    }

    public Guid BookId { get; }
    public string? UserId { get; }
    public string? FirstName { get; private set; }
    public string? LastName { get; private set; }
    public string? Comment { get; private set; }
    public int Rating { get; }

    internal static Guid CreateDeterministicFeedbackId(Guid bookId, string userId)
    {
        Span<byte> hash = stackalloc byte[32];
        SHA256.HashData(Encoding.UTF8.GetBytes($"{bookId:N}:{userId}"), hash);
        return new(hash[..16]);
    }

    /// <summary>
    ///     Marks the feedback for removal and raises a domain event to notify that the feedback has been deleted.
    /// </summary>
    /// <returns>The current instance of <see cref="Feedback" /> after registering the deletion event.</returns>
    public Feedback Remove()
    {
        RegisterDomainEvent(new FeedbackDeletedEvent(BookId, Rating, (Guid)Id));
        return this;
    }

    /// <summary>
    ///     Marks the feedback as reverted due to a downstream failure and raises a domain event.
    /// </summary>
    /// <returns>The current instance of <see cref="Feedback" /> after registering the revert event.</returns>
    public Feedback Revert()
    {
        RegisterDomainEvent(new FeedbackRevertedEvent(BookId));
        return this;
    }
}
