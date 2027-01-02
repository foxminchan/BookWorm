using BookWorm.SharedKernel.SeedWork;

namespace BookWorm.Basket.Domain.AggregatesModel.WishlistAggregate;

public sealed class CustomerWishlist() : AuditableEntity<CustomerId>, IAggregateRoot
{
    public const int MaxItems = 100;

    private readonly List<WishlistItem> _items = [];

    public CustomerWishlist([StringSyntax(StringSyntaxAttribute.GuidFormat)] string id)
        : this()
    {
        Id = CustomerId.From(id ?? throw new BasketDomainException("Customer ID cannot be null."));
    }

    public IReadOnlyCollection<WishlistItem> Items => _items.AsReadOnly();
    public string? FullName { get; private set; }
    public string? Email { get; private set; }

    /// <summary>
    ///     Rehydrates a <see cref="CustomerWishlist" /> from persisted state.
    /// </summary>
    /// <param name="id">The customer identifier formatted as a GUID string.</param>
    /// <param name="items">The persisted wishlist items to populate.</param>
    /// <param name="fullName">The optional customer display name.</param>
    /// <param name="email">The optional customer email address for price-drop alerts.</param>
    /// <returns>The rehydrated <see cref="CustomerWishlist" /> instance.</returns>
    public static CustomerWishlist Rehydrate(
        [StringSyntax(StringSyntaxAttribute.GuidFormat)] string id,
        IReadOnlyList<WishlistItem> items,
        string? fullName = null,
        string? email = null
    )
    {
        var wishlist = new CustomerWishlist
        {
            Id = CustomerId.From(id),
            FullName = fullName,
            Email = email,
        };
        wishlist._items.AddRange(items);
        return wishlist;
    }

    /// <summary>
    ///     Updates the contact details used when delivering wishlist price-drop notifications.
    /// </summary>
    /// <param name="fullName">The customer display name.</param>
    /// <param name="email">The customer email address.</param>
    public void UpdateContact(string? fullName, string? email)
    {
        if (!string.IsNullOrWhiteSpace(fullName))
        {
            FullName = fullName;
        }

        if (!string.IsNullOrWhiteSpace(email))
        {
            Email = email;
        }
    }

    /// <summary>
    ///     Adds a book to the wishlist. Adding a book that is already saved has no effect.
    /// </summary>
    /// <param name="bookId">The book identifier.</param>
    /// <param name="addedAt">The UTC time the book was saved.</param>
    /// <returns><see langword="true" /> if the book was added; <see langword="false" /> if it was already saved.</returns>
    /// <exception cref="BasketDomainException">The wishlist already contains <see cref="MaxItems" /> books.</exception>
    public bool AddItem(BookId bookId, DateTime addedAt)
    {
        if (!bookId.IsInitialized() || bookId.Value == Guid.Empty)
        {
            throw new BasketDomainException("Book ID cannot be empty.");
        }

        if (Contains(bookId))
        {
            return false;
        }

        if (_items.Count >= MaxItems)
        {
            throw new BasketDomainException($"Wishlist cannot contain more than {MaxItems} books.");
        }

        _items.Add(new(bookId, addedAt));
        return true;
    }

    /// <summary>
    ///     Removes a book from the wishlist.
    /// </summary>
    /// <param name="bookId">The book identifier.</param>
    /// <returns><see langword="true" /> if the book was removed; otherwise, <see langword="false" />.</returns>
    public bool RemoveItem(BookId bookId)
    {
        return _items.RemoveAll(i => i.Id == bookId) > 0;
    }

    /// <summary>
    ///     Determines whether the wishlist contains the specified book.
    /// </summary>
    /// <param name="bookId">The book identifier.</param>
    /// <returns><see langword="true" /> if the book is in the wishlist; otherwise, <see langword="false" />.</returns>
    public bool Contains(BookId bookId)
    {
        return _items.Exists(i => i.Id == bookId);
    }
}
