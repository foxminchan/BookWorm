using BookWorm.Chassis.Data.Repository;
using BookWorm.Chassis.Data.Specification;

namespace BookWorm.Ordering.WebHooks.Domain.AggregatesModel.DeliveryAggregate;

/// <summary>
///     Repository for persisting and querying <see cref="WebhookDelivery" /> aggregates.
/// </summary>
public interface IWebhookDeliveryRepository : IRepository<WebhookDelivery>
{
    /// <summary>
    ///     Retrieves a webhook delivery by its unique identifier.
    /// </summary>
    /// <param name="id">The delivery identifier.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The <see cref="WebhookDelivery" /> if found; otherwise, <see langword="null" />.</returns>
    Task<WebhookDelivery?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    ///     Retrieves a tracked webhook delivery for update by its unique identifier.
    /// </summary>
    /// <param name="id">The delivery identifier.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The tracked <see cref="WebhookDelivery" /> if found; otherwise, <see langword="null" />.</returns>
    Task<WebhookDelivery?> GetByIdForUpdateAsync(
        Guid id,
        CancellationToken cancellationToken = default
    );

    /// <summary>
    ///     Checks whether a delivery record already exists for the specified subscription and event identifier.
    /// </summary>
    /// <param name="subscriptionId">The subscription identifier.</param>
    /// <param name="eventId">The integration event identifier.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns><see langword="true" /> if a delivery already exists; otherwise, <see langword="false" />.</returns>
    Task<bool> ExistsAsync(
        WebhookSubscriptionId subscriptionId,
        string eventId,
        CancellationToken cancellationToken = default
    );

    /// <summary>
    ///     Returns the subset of <paramref name="subscriptionIds" /> that already have a delivery record for
    ///     <paramref name="eventId" />.
    /// </summary>
    /// <param name="subscriptionIds">The candidate subscription identifiers.</param>
    /// <param name="eventId">The integration event identifier.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>A set of subscription identifiers that already have a delivery for the event.</returns>
    Task<HashSet<WebhookSubscriptionId>> GetExistingSubscriptionIdsAsync(
        IReadOnlyCollection<WebhookSubscriptionId> subscriptionIds,
        string eventId,
        CancellationToken cancellationToken = default
    );

    /// <summary>
    ///     Adds a new webhook delivery record to the repository.
    /// </summary>
    /// <param name="delivery">The delivery entity to add.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The added <see cref="WebhookDelivery" />.</returns>
    Task<WebhookDelivery> AddAsync(
        WebhookDelivery delivery,
        CancellationToken cancellationToken = default
    );

    /// <summary>
    ///     Lists webhook deliveries matching the specified specification.
    /// </summary>
    /// <param name="spec">The query specification.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>A read-only list of matching webhook deliveries.</returns>
    Task<IReadOnlyList<WebhookDelivery>> ListAsync(
        ISpecification<WebhookDelivery> spec,
        CancellationToken cancellationToken = default
    );

    /// <summary>
    ///     Counts webhook deliveries for a subscription, optionally filtered by status.
    /// </summary>
    /// <param name="subscriptionId">The subscription identifier.</param>
    /// <param name="status">An optional delivery status filter.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The matching delivery count.</returns>
    Task<long> CountAsync(
        WebhookSubscriptionId subscriptionId,
        WebhookDeliveryStatus? status = null,
        CancellationToken cancellationToken = default
    );
}
