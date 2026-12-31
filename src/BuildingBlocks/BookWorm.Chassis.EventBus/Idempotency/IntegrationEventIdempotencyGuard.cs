using Microsoft.Extensions.Hosting;
using StackExchange.Redis;
using ZiggyCreatures.Caching.Fusion;

namespace BookWorm.Chassis.EventBus.Idempotency;

internal sealed class FusionCacheIdempotencyGuard(
    IFusionCache cache,
    IConnectionMultiplexer? redis = null,
    IHostEnvironment? environment = null
) : IIntegrationEventIdempotencyGuard
{
    private static readonly TimeSpan _defaultTtl = TimeSpan.FromHours(24);

    private readonly string? _servicePrefix = string.IsNullOrWhiteSpace(
        environment?.ApplicationName
    )
        ? null
        : environment.ApplicationName;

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
            options => options.SetDuration(effectiveTtl).SetFailSafe(false),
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

    private string FormatKey(string consumerName, Guid eventId)
    {
        return _servicePrefix is null
            ? $"idempotency:{consumerName}:{eventId:N}"
            : $"idempotency:{_servicePrefix}:{consumerName}:{eventId:N}";
    }
}
