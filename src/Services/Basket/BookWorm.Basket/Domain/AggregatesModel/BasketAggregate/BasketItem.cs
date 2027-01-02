using BookWorm.SharedKernel.SeedWork;

namespace BookWorm.Basket.Domain.AggregatesModel.BasketAggregate;

public sealed class BasketItem() : Entity<BookId>
{
    public BasketItem(BookId id, int quantity)
        : this()
    {
        Id = id;
        Quantity =
            quantity > 0
                ? quantity
                : throw new BasketDomainException("Quantity must be greater than zero.");
    }

    public int Quantity { get; }
}
