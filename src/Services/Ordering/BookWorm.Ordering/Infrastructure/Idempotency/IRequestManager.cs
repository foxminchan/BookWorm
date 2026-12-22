namespace BookWorm.Ordering.Infrastructure.Idempotency;

internal interface IRequestManager
{
    /// <summary>
    ///     Atomically records an idempotency key for a request so duplicate submissions are rejected.
    /// </summary>
    /// <param name="clientRequest">The request metadata keyed by its idempotency key.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>
    ///     <see langword="true" /> if the key was newly recorded; <see langword="false" /> if the key already exists.
    /// </returns>
    Task<bool> TryCreateAsync(
        ClientRequest clientRequest,
        CancellationToken cancellationToken = default
    );

    /// <summary>
    ///     Removes a previously recorded idempotency key so a failed request can be retried.
    ///     Defaults to a no-op for implementations that rely solely on TTL expiration.
    /// </summary>
    /// <param name="idempotencyKey">The idempotency key to release.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    async Task DeleteAsync(string idempotencyKey, CancellationToken cancellationToken = default)
    {
        await Task.CompletedTask;
    }
}
