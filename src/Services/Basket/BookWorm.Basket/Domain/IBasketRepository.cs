namespace BookWorm.Basket.Domain;

public interface IBasketRepository
{
    /// <summary>
    ///     Retrieves a customer basket by customer identifier.
    /// </summary>
    /// <param name="id">The customer identifier formatted as a GUID string.</param>
    /// <returns>The <see cref="CustomerBasket" /> if found; otherwise, <see langword="null" />.</returns>
    Task<CustomerBasket?> GetBasketAsync(
        [StringSyntax(StringSyntaxAttribute.GuidFormat)] string id
    );

    /// <summary>
    ///     Creates or updates a customer basket in storage.
    /// </summary>
    /// <param name="basket">The basket to persist.</param>
    /// <returns>The persisted <see cref="CustomerBasket" />, or <see langword="null" /> if the operation failed.</returns>
    Task<CustomerBasket?> CreateOrUpdateBasketAsync(CustomerBasket basket);

    /// <summary>
    ///     Deletes a customer basket by customer identifier.
    /// </summary>
    /// <param name="id">The customer identifier formatted as a GUID string.</param>
    /// <returns><see langword="true" /> if the basket was deleted; otherwise, <see langword="false" />.</returns>
    Task<bool> DeleteBasketAsync([StringSyntax(StringSyntaxAttribute.GuidFormat)] string id);
}
