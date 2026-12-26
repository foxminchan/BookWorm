using BookWorm.Catalog.Domain.Events;

namespace BookWorm.Catalog.Domain.AggregatesModel.BookAggregate;

public sealed class Book() : AuditableEntity<BookId>, IAggregateRoot, ISoftDelete
{
    public const int DefaultStockQuantity = 100;

    private readonly List<BookAuthor> _bookAuthors = [];

    public Book(
        string name,
        string? description,
        string? image,
        decimal price,
        decimal? priceSale,
        CategoryId categoryId,
        PublisherId publisherId,
        AuthorId[] authorIds
    )
        : this()
    {
        Name = !string.IsNullOrWhiteSpace(name)
            ? name
            : throw new CatalogDomainException("Book name is required.");
        Description = description;
        Image = image;
        Price = new(price, priceSale);
        Status = Status.InStock;
        StockQuantity = DefaultStockQuantity;
        CategoryId = categoryId;
        PublisherId = publisherId;
        _bookAuthors = [.. authorIds.Distinct().Select(authorId => new BookAuthor(authorId))];
        RegisterDomainEvent(new BookCreatedEvent());
    }

    public string? Name { get; private set; }
    public string? Description { get; private set; }
    public string? Image { get; private set; }

    public Price Price { get; private set; }

    public Status Status { get; private set; }
    public int StockQuantity { get; private set; }
    public double AverageRating { get; private set; }
    public int TotalReviews { get; private set; }
    public CategoryId? CategoryId { get; private set; }
    public Category? Category { get; private set; } = null!;
    public PublisherId? PublisherId { get; private set; }
    public Publisher? Publisher { get; private set; } = null!;

    public IReadOnlyCollection<BookAuthor> BookAuthors => _bookAuthors.AsReadOnly();
    public bool IsDeleted { get; set; }

    /// <summary>
    ///     Soft-deletes the book by setting <see cref="IsDeleted" /> to <see langword="true" /> and registers a
    ///     <see cref="BookChangedEvent" />.
    /// </summary>
    public void Delete()
    {
        IsDeleted = true;
        RegisterDomainEvent(new BookChangedEvent(Id));
    }

    /// <summary>
    ///     Sets the metadata for the book.
    /// </summary>
    /// <param name="description">The description of the book.</param>
    /// <param name="categoryId">The category ID of the book.</param>
    /// <param name="publisherId">The publisher ID of the book.</param>
    /// <param name="authorIds">The list of author IDs associated with the book.</param>
    /// <returns>The current <see cref="Book" /> instance for method chaining.</returns>
    /// <exception cref="CatalogDomainException">Thrown when <paramref name="description" /> is null or whitespace.</exception>
    public Book SetMetadata(
        string? description,
        CategoryId categoryId,
        PublisherId publisherId,
        AuthorId[] authorIds
    )
    {
        Description = !string.IsNullOrWhiteSpace(description)
            ? description
            : throw new CatalogDomainException("Book description is required.");
        CategoryId = categoryId;
        PublisherId = publisherId;
        var existingAuthorIds = _bookAuthors.Select(ba => ba.AuthorId).ToHashSet();
        _bookAuthors.AddRange(
            authorIds
                .Distinct()
                .Where(existingAuthorIds.Add)
                .Select(authorId => new BookAuthor(authorId))
        );
        return this;
    }

    /// <summary>
    ///     Updates the book details.
    /// </summary>
    /// <param name="name">The name of the book.</param>
    /// <param name="description">The description of the book.</param>
    /// <param name="price">The price of the book.</param>
    /// <param name="priceSale">The sale price of the book.</param>
    /// <param name="image">The image of the book.</param>
    /// <param name="categoryId">The category ID of the book.</param>
    /// <param name="publisherId">The publisher ID of the book.</param>
    /// <param name="authorIds">The list of author IDs associated with the book.</param>
    /// <returns>The current <see cref="Book" /> instance for method chaining.</returns>
    /// <exception cref="CatalogDomainException">Thrown when <paramref name="name" /> is null or whitespace.</exception>
    public Book Update(
        string name,
        string? description,
        decimal price,
        decimal? priceSale,
        string? image,
        CategoryId categoryId,
        PublisherId publisherId,
        AuthorId[] authorIds
    )
    {
        Name = !string.IsNullOrWhiteSpace(name)
            ? name
            : throw new CatalogDomainException("Book name is required.");
        Description = description;
        Price = new(price, priceSale);
        CategoryId = categoryId;
        PublisherId = publisherId;
        Image = image;
        _bookAuthors.Clear();
        _bookAuthors.AddRange(authorIds.Distinct().Select(authorId => new BookAuthor(authorId)));

        RegisterDomainEvent(new BookChangedEvent(Id));
        return this;
    }

    /// <summary>
    ///     Adds a rating to the book and updates the average rating.
    /// </summary>
    /// <param name="rating">The rating to add.</param>
    /// <returns>The current <see cref="Book" /> instance for method chaining.</returns>
    public Book AddRating(int rating)
    {
        AverageRating = ((AverageRating * TotalReviews) + rating) / (TotalReviews + 1);
        TotalReviews++;
        RegisterDomainEvent(new BookChangedEvent(Id));
        return this;
    }

    /// <summary>
    ///     Removes a rating from the book and updates the average rating.
    /// </summary>
    /// <param name="rating">The rating to remove.</param>
    /// <returns>The current <see cref="Book" /> instance for method chaining.</returns>
    public Book RemoveRating(int rating)
    {
        if (TotalReviews <= 1)
        {
            AverageRating = 0;
            TotalReviews = 0;
        }
        else
        {
            AverageRating = ((AverageRating * TotalReviews) - rating) / (TotalReviews - 1);
            TotalReviews--;
        }

        RegisterDomainEvent(new BookChangedEvent(Id));
        return this;
    }

    /// <summary>
    ///     Attempts to reserve the specified quantity from available stock.
    ///     Updates <see cref="Status" /> to <see cref="Status.OutOfStock" /> when stock reaches zero
    ///     and registers a <see cref="BookChangedEvent" /> on success.
    /// </summary>
    /// <param name="quantity">The number of units to reserve. Must be greater than zero.</param>
    /// <returns>
    ///     <see langword="true" /> if sufficient stock was available and reserved; otherwise,
    ///     <see langword="false" />.
    /// </returns>
    /// <exception cref="CatalogDomainException">
    ///     Thrown when <paramref name="quantity" /> is less than or equal to zero.
    /// </exception>
    public bool TryReserveStock(int quantity)
    {
        if (quantity <= 0)
        {
            throw new CatalogDomainException("Reserve quantity must be greater than zero.");
        }

        if (StockQuantity < quantity)
        {
            return false;
        }

        StockQuantity -= quantity;
        Status = StockQuantity == 0 ? Status.OutOfStock : Status.InStock;
        RegisterDomainEvent(new BookChangedEvent(Id));
        return true;
    }

    /// <summary>
    ///     Releases a previously reserved quantity back into available stock, sets
    ///     <see cref="Status" /> to <see cref="Status.InStock" />, and registers a
    ///     <see cref="BookChangedEvent" />.
    /// </summary>
    /// <param name="quantity">The number of units to release back into stock. Must be greater than zero.</param>
    /// <returns>The current <see cref="Book" /> instance for method chaining.</returns>
    /// <exception cref="CatalogDomainException">
    ///     Thrown when <paramref name="quantity" /> is less than or equal to zero.
    /// </exception>
    public Book ReleaseStock(int quantity)
    {
        if (quantity <= 0)
        {
            throw new CatalogDomainException("Release quantity must be greater than zero.");
        }

        StockQuantity += quantity;
        Status = Status.InStock;
        RegisterDomainEvent(new BookChangedEvent(Id));
        return this;
    }

    /// <summary>
    ///     Sets the available stock quantity directly, updates <see cref="Status" /> to
    ///     <see cref="Status.OutOfStock" /> when zero or <see cref="Status.InStock" /> otherwise, and
    ///     registers a <see cref="BookChangedEvent" />.
    /// </summary>
    /// <param name="stockQuantity">The new stock quantity. Must be zero or greater.</param>
    /// <returns>The current <see cref="Book" /> instance for method chaining.</returns>
    /// <exception cref="CatalogDomainException">Thrown when <paramref name="stockQuantity" /> is negative.</exception>
    public Book SetStockQuantity(int stockQuantity)
    {
        if (stockQuantity < 0)
        {
            throw new CatalogDomainException("Stock quantity cannot be negative.");
        }

        StockQuantity = stockQuantity;
        Status = stockQuantity == 0 ? Status.OutOfStock : Status.InStock;
        RegisterDomainEvent(new BookChangedEvent(Id));
        return this;
    }
}
