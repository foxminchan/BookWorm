using StackExchange.Redis;
using ZiggyCreatures.Caching.Fusion;

namespace BookWorm.Chassis.EventBus.Idempotency;

internal sealed class FusionCacheIdempotencyGuard(
    IFusionCache cache,
    IConnectionMultiplexer? redis = null
) : IIntegrationEventIdempotencyGuard
{
    private static readonly TimeSpan _defaultTtl = TimeSpan.FromHours(24);

    public async Task<bool> TryAcquireAsync(
        Guid eventId,
        string consumerName,
        TimeSpan? ttl = null,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(consumerName);
        cancellationToken.ThrowIfCancellationRequested();

        var key = FormatKey(consumerName, eventId);
        var effectiveTtl = ttl ?? _defaultTtl;

        if (redis is not null)
        {
            return await redis.GetDatabase().StringSetAsync(key, "1", effectiveTtl, When.NotExists);
        }

        var acquired = false;

        await cache.GetOrSetAsync<bool>(
            key,
            (_, _) =>
            {
                acquired = true;
                return Task.FromResult(true);
            },
            new FusionCacheEntryOptions(effectiveTtl) { IsFailSafeEnabled = false },
            cancellationToken
        );

        return acquired;
    }

    public async Task ReleaseAsync(
        Guid eventId,
        string consumerName,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(consumerName);
        cancellationToken.ThrowIfCancellationRequested();

        var key = FormatKey(consumerName, eventId);

        if (redis is not null)
        {
            await redis.GetDatabase().KeyDeleteAsync(key);
            return;
        }

        await cache.RemoveAsync(key, token: cancellationToken);
    }

    private static string FormatKey(string consumerName, Guid eventId)
    {
        return $"idempotency:{consumerName}:{eventId:N}";
    }
}
