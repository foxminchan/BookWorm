namespace BookWorm.Basket.Domain;

public interface IWishlistRepository
{
    /// <summary>
    ///     Retrieves a customer wishlist by customer identifier.
    /// </summary>
    /// <param name="id">The customer identifier formatted as a GUID string.</param>
    /// <returns>The <see cref="CustomerWishlist" /> if found; otherwise, <see langword="null" />.</returns>
    Task<CustomerWishlist?> GetWishlistAsync(
        [StringSyntax(StringSyntaxAttribute.GuidFormat)] string id
    );

    /// <summary>
    ///     Creates or updates a customer wishlist in storage.
    /// </summary>
    /// <param name="wishlist">The wishlist to persist.</param>
    /// <returns><see langword="true" /> if the wishlist was saved; otherwise, <see langword="false" />.</returns>
    Task<bool> SaveWishlistAsync(CustomerWishlist wishlist);

    /// <summary>
    ///     Retrieves all wishlists that currently contain the specified book.
    /// </summary>
    /// <param name="bookId">The book identifier formatted as a GUID string.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>A read-only list of wishlists containing the book.</returns>
    Task<IReadOnlyList<CustomerWishlist>> GetWishlistsByBookIdAsync(
        [StringSyntax(StringSyntaxAttribute.GuidFormat)] string bookId,
        CancellationToken cancellationToken = default
    );
}
