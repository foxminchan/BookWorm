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
}
