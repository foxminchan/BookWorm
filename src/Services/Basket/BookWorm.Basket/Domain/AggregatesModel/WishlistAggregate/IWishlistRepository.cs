namespace BookWorm.Basket.Domain.AggregatesModel.WishlistAggregate;

public interface IWishlistRepository
{
    /// <summary>
    ///     Retrieves a customer wishlist by customer identifier.
    /// </summary>
    /// <param name="id">The customer identifier formatted as a GUID string.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The <see cref="CustomerWishlist" /> if found; otherwise, <see langword="null" />.</returns>
    Task<CustomerWishlist?> GetWishlistAsync(
        [StringSyntax(StringSyntaxAttribute.GuidFormat)] string id,
        CancellationToken cancellationToken = default
    );

    /// <summary>
    ///     Creates or updates a customer wishlist in storage.
    /// </summary>
    /// <param name="wishlist">The wishlist to persist.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns><see langword="true" /> if the wishlist was saved; otherwise, <see langword="false" />.</returns>
    Task<bool> SaveWishlistAsync(
        CustomerWishlist wishlist,
        CancellationToken cancellationToken = default
    );

    /// <summary>
    ///     Atomically reads, mutates, and persists a customer wishlist using optimistic concurrency.
    /// </summary>
    /// <param name="id">The customer identifier formatted as a GUID string.</param>
    /// <param name="mutate">
    ///     A delegate that receives the current wishlist (or <see langword="null" /> if none exists) and
    ///     returns the updated wishlist to persist, or <see langword="null" /> to abort without writing.
    /// </param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns><see langword="true" /> if the mutation committed or was a no-op; otherwise, <see langword="false" />.</returns>
    Task<bool> UpdateWishlistAsync(
        [StringSyntax(StringSyntaxAttribute.GuidFormat)] string id,
        Func<CustomerWishlist?, CustomerWishlist?> mutate,
        CancellationToken cancellationToken = default
    );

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
