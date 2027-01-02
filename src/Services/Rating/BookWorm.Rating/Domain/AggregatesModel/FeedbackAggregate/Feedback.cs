using BookWorm.Rating.Domain.Events;
using BookWorm.Rating.Domain.Exceptions;

namespace BookWorm.Rating.Domain.AggregatesModel.FeedbackAggregate;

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
        ModerationStatus = ModerationStatus.Approved;

        RegisterDomainEvent(new FeedbackCreatedEvent((Guid)BookId, Rating, (Guid)Id));
    }

    public BookId BookId { get; }
    public UserId? UserId { get; private set; }
    public string? FirstName { get; private set; }
    public string? LastName { get; private set; }
    public string? Comment { get; private set; }
    public int Rating { get; }
    public bool IsVerifiedPurchase { get; private set; }
    public ModerationStatus ModerationStatus { get; private set; }
    public string? ModerationReason { get; private set; }

    /// <summary>
    ///     Creates a feedback entry awaiting automated moderation and registers
    ///     <see cref="FeedbackModerationRequestedEvent" /> instead of publishing it immediately.
    /// </summary>
    public static Feedback CreatePending(
        BookId bookId,
        string? firstName,
        string? lastName,
        string? comment,
        int rating,
        UserId? userId = null,
        bool isVerifiedPurchase = false
    )
    {
        var feedback = new Feedback(
            bookId,
            firstName,
            lastName,
            comment,
            rating,
            userId,
            isVerifiedPurchase
        );
        feedback.ClearDomainEvents();
        feedback.ModerationStatus = ModerationStatus.Pending;
        feedback.RegisterDomainEvent(
            new FeedbackModerationRequestedEvent((Guid)feedback.BookId, (Guid)feedback.Id)
        );
        return feedback;
    }

    /// <summary>
    ///     Approves the feedback so it becomes visible on the storefront and contributes to book ratings.
    /// </summary>
    /// <returns>The current instance of <see cref="Feedback" />.</returns>
    public Feedback ApproveModeration()
    {
        if (ModerationStatus == ModerationStatus.Approved)
        {
            return this;
        }

        ModerationStatus = ModerationStatus.Approved;
        ModerationReason = null;
        RegisterDomainEvent(new FeedbackCreatedEvent((Guid)BookId, Rating, (Guid)Id));
        RegisterDomainEvent(new FeedbackModeratedEvent((Guid)BookId, (Guid)Id));
        return this;
    }

    /// <summary>
    ///     Flags the feedback for manual staff review with an optional reason.
    /// </summary>
    /// <param name="reason">The reason the review was flagged.</param>
    /// <returns>The current instance of <see cref="Feedback" />.</returns>
    public Feedback FlagModeration(string reason)
    {
        if (ModerationStatus == ModerationStatus.Flagged)
        {
            return this;
        }

        var wasApproved = ModerationStatus == ModerationStatus.Approved;
        ModerationStatus = ModerationStatus.Flagged;
        ModerationReason = reason;

        if (wasApproved)
        {
            RegisterDomainEvent(new FeedbackDeletedEvent((Guid)BookId, Rating, (Guid)Id));
        }

        RegisterDomainEvent(new FeedbackModeratedEvent((Guid)BookId, (Guid)Id));
        return this;
    }

    /// <summary>
    ///     Rejects the feedback so it stays hidden from the storefront.
    /// </summary>
    /// <param name="reason">An optional reason for the rejection.</param>
    /// <returns>The current instance of <see cref="Feedback" />.</returns>
    public Feedback RejectModeration(string? reason = null)
    {
        if (ModerationStatus == ModerationStatus.Rejected)
        {
            return this;
        }

        var wasApproved = ModerationStatus == ModerationStatus.Approved;
        ModerationStatus = ModerationStatus.Rejected;
        if (!string.IsNullOrWhiteSpace(reason))
        {
            ModerationReason = reason;
        }

        if (wasApproved)
        {
            RegisterDomainEvent(new FeedbackDeletedEvent((Guid)BookId, Rating, (Guid)Id));
        }

        RegisterDomainEvent(new FeedbackModeratedEvent((Guid)BookId, (Guid)Id));
        return this;
    }

    /// <summary>
    ///     Marks the feedback for removal and raises a domain event to notify that the feedback has been deleted.
    /// </summary>
    /// <returns>The current instance of <see cref="Feedback" /> after registering the deletion event.</returns>
    public Feedback Remove()
    {
        if (ModerationStatus == ModerationStatus.Approved)
        {
            RegisterDomainEvent(new FeedbackDeletedEvent((Guid)BookId, Rating, (Guid)Id));
        }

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
