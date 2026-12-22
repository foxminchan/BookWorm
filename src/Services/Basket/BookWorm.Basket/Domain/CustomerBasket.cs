using BookWorm.SharedKernel.SeedWork;

namespace BookWorm.Basket.Domain;

public sealed class CustomerBasket() : AuditableEntity<CustomerId>
{
    private readonly List<BasketItem> _basketItems = [];

    public CustomerBasket(
        [StringSyntax(StringSyntaxAttribute.GuidFormat)] string id,
        IReadOnlyList<BasketItem> items
    )
        : this()
    {
        Id = CustomerId.From(id ?? throw new BasketDomainException("Customer ID cannot be null."));
        _basketItems =
            items.Count > 0
                ? [.. items]
                : throw new BasketDomainException("Basket must contain at least one item.");
    }

    public IReadOnlyCollection<BasketItem> Items => _basketItems.AsReadOnly();

    /// <summary>
    ///     Rehydrates a <see cref="CustomerBasket" /> from persisted state without enforcing non-empty item validation.
    /// </summary>
    /// <param name="id">The customer identifier formatted as a GUID string.</param>
    /// <param name="items">The persisted basket items to populate.</param>
    /// <returns>The rehydrated <see cref="CustomerBasket" /> instance.</returns>
    public static CustomerBasket Rehydrate(
        [StringSyntax(StringSyntaxAttribute.GuidFormat)] string id,
        IReadOnlyList<BasketItem> items
    )
    {
        var basket = new CustomerBasket { Id = CustomerId.From(id) };
        basket._basketItems.AddRange(items);
        return basket;
    }

    /// <summary>
    ///     Updates the customer basket by replacing all existing items with the provided items.
    /// </summary>
    /// <param name="requestItems">The list of basket items to replace the current items with.</param>
    /// <returns>The current instance of <see cref="CustomerBasket" /> with updated items.</returns>
    public CustomerBasket Update(IReadOnlyList<BasketItem> requestItems)
    {
        _basketItems.Clear();
        _basketItems.AddRange(requestItems);
        return this;
    }
}
