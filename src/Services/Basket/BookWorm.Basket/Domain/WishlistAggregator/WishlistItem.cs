using BookWorm.SharedKernel.SeedWork;

namespace BookWorm.Basket.Domain.WishlistAggregator;

public sealed class WishlistItem() : Entity<BookId>
{
    public WishlistItem(BookId id, DateTime addedAt)
        : this()
    {
        Id = id;
        AddedAt = addedAt;
    }

    public DateTime AddedAt { get; }
}
