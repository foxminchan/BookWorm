namespace BookWorm.Ordering.Infrastructure.Idempotency;

internal interface IRequestManager
{
    Task<bool> TryCreateAsync(
        ClientRequest clientRequest,
        CancellationToken cancellationToken = default
    );

    async Task DeleteAsync(string idempotencyKey, CancellationToken cancellationToken = default)
    {
        await Task.CompletedTask;
    }
}
