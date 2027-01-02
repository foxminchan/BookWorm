namespace BookWorm.Catalog.Domain.AggregatesModel.StockAlertAggregate;

public sealed class StockAlert() : Entity<StockAlertId>, IAggregateRoot
{
    public StockAlert(
        BookId bookId,
        string userId,
        string? fullName,
        string email,
        DateTime createdAt
    )
        : this()
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            throw new CatalogDomainException("User ID is required for a stock alert.");
        }

        if (string.IsNullOrWhiteSpace(email))
        {
            throw new CatalogDomainException("Email address is required for a stock alert.");
        }

        BookId = bookId;
        UserId = userId;
        FullName = fullName;
        Email = email;
        CreatedAt = createdAt;
    }

    public BookId BookId { get; private set; }
    public string UserId { get; private set; } = string.Empty;
    public string? FullName { get; private set; }
    public string Email { get; private set; } = string.Empty;
    public DateTime CreatedAt { get; private set; }
    public DateTime? NotifiedAt { get; private set; }

    public bool IsPending => NotifiedAt is null;

    /// <summary>
    ///     Marks the stock alert as notified at the specified timestamp.
    /// </summary>
    /// <param name="notifiedAt">The UTC timestamp when the restocking notification was published.</param>
    public void MarkNotified(DateTime notifiedAt)
    {
        NotifiedAt = notifiedAt;
    }

    /// <summary>
    ///     Reactivates a previously notified stock alert with updated contact details and timestamp.
    /// </summary>
    /// <param name="fullName">The subscriber's display name, if available.</param>
    /// <param name="email">The subscriber's email address.</param>
    /// <param name="createdAt">The UTC timestamp when the alert was reactivated.</param>
    /// <exception cref="CatalogDomainException">
    ///     Thrown when <paramref name="email" /> is null or whitespace.
    /// </exception>
    public void Reactivate(string? fullName, string email, DateTime createdAt)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            throw new CatalogDomainException("Email address is required for a stock alert.");
        }

        FullName = fullName;
        Email = email;
        CreatedAt = createdAt;
        NotifiedAt = null;
    }
}
