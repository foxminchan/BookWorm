namespace BookWorm.Ordering.Domain.AggregatesModel.OrderAggregate;

public sealed class OrderItem() : Entity
{
    public OrderItem(BookId bookId, int quantity, decimal price)
        : this()
    {
        BookId = bookId;
        Quantity =
            quantity > 0
                ? quantity
                : throw new OrderingDomainException("Quantity must be greater than zero");
        Price =
            price >= 0
                ? price
                : throw new OrderingDomainException("Price must be greater than or equal to zero");
    }

    public int Quantity { get; }
    public decimal Price { get; }
    public BookId BookId { get; private set; }
    public OrderId OrderId { get; private set; }
    public Order? Order { get; private set; } = null!;

    /// <summary>
    ///     Calculates the total line price for this order item (<see cref="Price" /> multiplied by <see cref="Quantity" />).
    /// </summary>
    /// <returns>The total price for this order item.</returns>
    public decimal GetTotalPrice()
    {
        return Price * Quantity;
    }
}
