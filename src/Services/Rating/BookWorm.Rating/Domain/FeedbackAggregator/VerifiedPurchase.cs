namespace BookWorm.Rating.Domain.FeedbackAggregator;

public sealed class VerifiedPurchase() : IAggregateRoot
{
    public VerifiedPurchase(BookId bookId, UserId userId, Guid orderId, DateTime purchasedAt)
        : this()
    {
        Id = CreateId(userId, bookId);
        BookId = bookId;
        UserId = userId;
        OrderId = orderId;
        PurchasedAt = purchasedAt;
    }

    public string Id { get; private set; } = string.Empty;
    public BookId BookId { get; private set; }
    public UserId UserId { get; private set; }
    public Guid OrderId { get; private set; }
    public DateTime PurchasedAt { get; private set; }

    public static string CreateId(UserId userId, BookId bookId)
    {
        return $"{(Guid)userId}:{(Guid)bookId}";
    }
}
