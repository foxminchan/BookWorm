namespace BookWorm.Rating.Domain.AggregatesModel.VerifiedPurchaseAggregate;

public sealed class VerifiedPurchase() : Entity<VerifiedPurchaseId>, IAggregateRoot
{
    public VerifiedPurchase(BookId bookId, UserId userId, OrderId orderId, DateTime purchasedAt)
        : this()
    {
        Id = CreateId(userId, bookId);
        BookId = bookId;
        UserId = userId;
        OrderId = orderId;
        PurchasedAt = purchasedAt;
    }

    public BookId BookId { get; private set; }
    public UserId UserId { get; private set; }
    public OrderId OrderId { get; private set; }
    public DateTime PurchasedAt { get; private set; }

    /// <summary>
    ///     Creates a deterministic identifier for a user's verified purchase of a book.
    /// </summary>
    /// <param name="userId">The buyer's user identifier.</param>
    /// <param name="bookId">The purchased book identifier.</param>
    /// <returns>A <see cref="VerifiedPurchaseId" /> in the format <c>{userId}:{bookId}</c>.</returns>
    public static VerifiedPurchaseId CreateId(UserId userId, BookId bookId)
    {
        return VerifiedPurchaseId.From($"{(Guid)userId}:{(Guid)bookId}");
    }
}
