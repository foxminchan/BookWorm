using BookWorm.Chassis.Data.Repository;
using BookWorm.Chassis.Data.Specification;

namespace BookWorm.Ordering.WebHooks.Domain.AggregatesModel.SubscriptionAggregate;

public interface IWebhookSubscriptionRepository : IRepository<WebhookSubscription>
{
    /// <summary>
    ///     Retrieves a webhook subscription by its unique identifier.
    /// </summary>
    /// <param name="id">The subscription identifier.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The <see cref="WebhookSubscription" /> if found; otherwise, <see langword="null" />.</returns>
    Task<WebhookSubscription?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    ///     Retrieves a tracked webhook subscription for update by its unique identifier.
    /// </summary>
    /// <param name="id">The subscription identifier.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The tracked <see cref="WebhookSubscription" /> if found; otherwise, <see langword="null" />.</returns>
    Task<WebhookSubscription?> GetByIdForUpdateAsync(
        Guid id,
        CancellationToken cancellationToken = default
    );

    /// <summary>
    ///     Adds a new webhook subscription to the repository.
    /// </summary>
    /// <param name="subscription">The subscription entity to add.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The added <see cref="WebhookSubscription" />.</returns>
    Task<WebhookSubscription> AddAsync(
        WebhookSubscription subscription,
        CancellationToken cancellationToken = default
    );

    /// <summary>
    ///     Lists webhook subscriptions matching the specified specification.
    /// </summary>
    /// <param name="spec">The query specification.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>A read-only list of matching webhook subscriptions.</returns>
    Task<IReadOnlyList<WebhookSubscription>> ListAsync(
        ISpecification<WebhookSubscription> spec,
        CancellationToken cancellationToken = default
    );

    /// <summary>
    ///     Counts the total number of webhook subscriptions.
    /// </summary>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The total subscription count.</returns>
    Task<long> CountAsync(CancellationToken cancellationToken = default);

    /// <summary>
    ///     Deletes a webhook subscription by its unique identifier.
    /// </summary>
    /// <param name="id">The subscription identifier.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns><see langword="true" /> if a subscription was deleted; otherwise, <see langword="false" />.</returns>
    Task<bool> DeleteByIdAsync(Guid id, CancellationToken cancellationToken = default);
}
