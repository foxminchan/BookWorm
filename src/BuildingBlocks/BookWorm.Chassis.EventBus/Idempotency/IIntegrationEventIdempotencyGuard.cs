namespace BookWorm.Chassis.EventBus.Idempotency;

public interface IIntegrationEventIdempotencyGuard
{
    /// <summary>
    ///     Tries to acquire an idempotency lock for <paramref name="eventId" /> and
    ///     <paramref name="consumerName" /> for the given TTL.
    /// </summary>
    /// <param name="eventId">Integration event ID.</param>
    /// <param name="consumerName">Consumer acquiring the lock.</param>
    /// <param name="ttl">Lock duration. Uses the default TTL when omitted.</param>
    /// <param name="cancellationToken">Cancels the lock acquisition.</param>
    /// <returns>
    ///     <see langword="true" /> if this consumer acquired the lock;
    ///     <see langword="false" /> if another consumer already holds it.
    /// </returns>
    Task<bool> TryAcquireAsync(
        Guid eventId,
        string consumerName,
        TimeSpan? ttl = null,
        CancellationToken cancellationToken = default
    );

    /// <summary>
    ///     Releases an idempotency lock after a transient failure so the broker can retry.
    /// </summary>
    /// <param name="eventId">Integration event ID.</param>
    /// <param name="consumerName">Consumer releasing the lock.</param>
    /// <param name="cancellationToken">Cancels the release.</param>
    async Task ReleaseAsync(
        Guid eventId,
        string consumerName,
        CancellationToken cancellationToken = default
    )
    {
        await Task.CompletedTask;
    }
}
