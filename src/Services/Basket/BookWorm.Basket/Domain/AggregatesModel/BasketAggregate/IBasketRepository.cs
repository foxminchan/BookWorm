namespace BookWorm.Basket.Domain.AggregatesModel.BasketAggregate;

public interface IBasketRepository
{
    /// <summary>
    ///     Retrieves a customer basket by customer identifier.
    /// </summary>
    /// <param name="id">The customer identifier formatted as a GUID string.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The <see cref="CustomerBasket" /> if found; otherwise, <see langword="null" />.</returns>
    Task<CustomerBasket?> GetBasketAsync(
        [StringSyntax(StringSyntaxAttribute.GuidFormat)] string id,
        CancellationToken cancellationToken = default
    );

    /// <summary>
    ///     Creates or updates a customer basket in storage.
    /// </summary>
    /// <param name="basket">The basket to persist.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The persisted <see cref="CustomerBasket" />, or <see langword="null" /> if the operation failed.</returns>
    Task<CustomerBasket?> CreateOrUpdateBasketAsync(
        CustomerBasket basket,
        CancellationToken cancellationToken = default
    );

    /// <summary>
    ///     Deletes a customer basket by customer identifier.
    /// </summary>
    /// <param name="id">The customer identifier formatted as a GUID string.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns><see langword="true" /> if the basket was deleted; otherwise, <see langword="false" />.</returns>
    Task<bool> DeleteBasketAsync(
        [StringSyntax(StringSyntaxAttribute.GuidFormat)] string id,
        CancellationToken cancellationToken = default
    );

    /// <summary>
    ///     Retrieves baskets that have been inactive for at least <paramref name="threshold" /> and have not yet been
    ///     reminded.
    /// </summary>
    /// <param name="threshold">The minimum inactivity duration before a basket is considered abandoned.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>A list of abandoned <see cref="CustomerBasket" /> instances.</returns>
    Task<IReadOnlyList<CustomerBasket>> GetAbandonedBasketsAsync(
        TimeSpan threshold,
        CancellationToken cancellationToken = default
    );

    /// <summary>
    ///     Marks a basket as having had an abandonment reminder sent so it is not reminded again until modified.
    /// </summary>
    /// <param name="id">The customer identifier formatted as a GUID string.</param>
    /// <param name="remindedAtUtc">The UTC timestamp when the reminder was sent.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    Task MarkReminderSentAsync(
        [StringSyntax(StringSyntaxAttribute.GuidFormat)] string id,
        DateTime remindedAtUtc,
        CancellationToken cancellationToken = default
    );
}
