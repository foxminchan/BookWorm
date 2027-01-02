using BookWorm.SharedKernel.SeedWork;

namespace BookWorm.Basket.Domain.AggregatesModel.BasketAggregate;

public sealed class CustomerBasket() : AuditableEntity<CustomerId>, IAggregateRoot
{
    private readonly List<BasketItem> _basketItems = [];

    public CustomerBasket(
        [StringSyntax(StringSyntaxAttribute.GuidFormat)] string id,
        IReadOnlyList<BasketItem> items,
        string? fullName = null,
        string? email = null
    )
        : this()
    {
        Id = CustomerId.From(id ?? throw new BasketDomainException("Customer ID cannot be null."));
        _basketItems =
            items.Count > 0
                ? [.. items]
                : throw new BasketDomainException("Basket must contain at least one item.");
        FullName = fullName;
        Email = email;
        LastActivityAtUtc = DateTime.UtcNow;
    }

    public IReadOnlyCollection<BasketItem> Items => _basketItems.AsReadOnly();

    public string? FullName { get; private set; }

    public string? Email { get; private set; }

    public DateTime? LastActivityAtUtc { get; private set; }

    public DateTime? RemindedAtUtc { get; private set; }

    /// <summary>
    ///     Rehydrates a <see cref="CustomerBasket" /> from persisted state without enforcing non-empty item validation.
    /// </summary>
    /// <param name="id">The customer identifier formatted as a GUID string.</param>
    /// <param name="items">The persisted basket items to populate.</param>
    /// <param name="fullName">The customer display name if captured.</param>
    /// <param name="email">The customer email address if captured.</param>
    /// <param name="lastActivityAtUtc">The last time the basket was created or modified (UTC).</param>
    /// <param name="remindedAtUtc">The timestamp when an abandonment reminder was last sent (UTC).</param>
    /// <returns>The rehydrated <see cref="CustomerBasket" /> instance.</returns>
    public static CustomerBasket Rehydrate(
        [StringSyntax(StringSyntaxAttribute.GuidFormat)] string id,
        IReadOnlyList<BasketItem> items,
        string? fullName = null,
        string? email = null,
        DateTime? lastActivityAtUtc = null,
        DateTime? remindedAtUtc = null
    )
    {
        var basket = new CustomerBasket
        {
            Id = CustomerId.From(id),
            FullName = fullName,
            Email = email,
            LastActivityAtUtc = lastActivityAtUtc,
            RemindedAtUtc = remindedAtUtc,
        };
        basket._basketItems.AddRange(items);
        return basket;
    }

    /// <summary>
    ///     Updates the customer basket by replacing all existing items with the provided items.
    /// </summary>
    /// <param name="requestItems">The list of basket items to replace the current items with.</param>
    /// <param name="fullName">The updated customer display name, if available.</param>
    /// <param name="email">The updated customer email address, if available.</param>
    /// <returns>The current instance of <see cref="CustomerBasket" /> with updated items.</returns>
    public CustomerBasket Update(
        IReadOnlyList<BasketItem> requestItems,
        string? fullName = null,
        string? email = null
    )
    {
        _basketItems.Clear();
        _basketItems.AddRange(requestItems);
        if (!string.IsNullOrWhiteSpace(fullName))
        {
            FullName = fullName;
        }

        if (!string.IsNullOrWhiteSpace(email))
        {
            Email = email;
        }

        LastActivityAtUtc = DateTime.UtcNow;
        RemindedAtUtc = null;
        return this;
    }

    /// <summary>
    ///     Marks the basket as having had an abandonment reminder sent.
    /// </summary>
    /// <param name="remindedAtUtc">The UTC timestamp when the reminder was sent.</param>
    public void MarkReminderSent(DateTime remindedAtUtc)
    {
        RemindedAtUtc = remindedAtUtc;
    }
}
