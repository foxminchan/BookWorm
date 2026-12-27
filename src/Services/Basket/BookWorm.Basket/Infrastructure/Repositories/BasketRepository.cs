using System.Text.Json;
using BookWorm.Chassis.Logging;
using StackExchange.Redis;

namespace BookWorm.Basket.Infrastructure.Repositories;

internal sealed partial class BasketRepository(
    ILogger<BasketRepository> logger,
    IConnectionMultiplexer redis
) : IBasketRepository
{
    private const string ActivityIndexKey = "basket:activity";
    private static readonly TimeSpan _basketTtl = TimeSpan.FromDays(30);

    public async Task<CustomerBasket?> GetBasketAsync(
        [StringSyntax(StringSyntaxAttribute.GuidFormat)] string id
    )
    {
        var database = redis.GetDatabase();
        var data = await database.StringGetAsync(GetBasketKey(id));

        if (data.IsNullOrEmpty || (byte[]?)data is not { } bytes)
        {
            return null;
        }

        var snapshot = JsonSerializer.Deserialize(
            bytes,
            BasketSerializationContext.Default.CustomerBasketSnapshot
        );

        return snapshot is null
            ? null
            : CustomerBasket.Rehydrate(
                snapshot.Id,
                [.. snapshot.Items.Select(i => new BasketItem(i.Id, i.Quantity))],
                snapshot.FullName,
                snapshot.Email,
                snapshot.LastActivityAtUtc,
                snapshot.RemindedAtUtc
            );
    }

    public async Task<CustomerBasket?> CreateOrUpdateBasketAsync(CustomerBasket basket)
    {
        var database = redis.GetDatabase();
        var lastActivityAtUtc = basket.LastActivityAtUtc ?? DateTime.UtcNow;
        var basketId = (string)basket.Id;
        var snapshot = new CustomerBasketSnapshot(
            basketId,
            [.. basket.Items.Select(i => new BasketItemSnapshot(i.Id!, i.Quantity))],
            basket.FullName,
            basket.Email,
            lastActivityAtUtc,
            basket.RemindedAtUtc
        );

        var json = JsonSerializer.Serialize(
            snapshot,
            BasketSerializationContext.Default.CustomerBasketSnapshot
        );

        var created = await database.StringSetAsync(GetBasketKey(basketId), json, _basketTtl);

        if (created)
        {
            if (basket.RemindedAtUtc is null)
            {
                var score = new DateTimeOffset(
                    DateTime.SpecifyKind(lastActivityAtUtc, DateTimeKind.Utc)
                ).ToUnixTimeSeconds();
                await database.SortedSetAddAsync(ActivityIndexKey, basketId, score);
            }
            else
            {
                await database.SortedSetRemoveAsync(ActivityIndexKey, basketId);
            }

            return basket;
        }

        LogUpdateBasketFailed(logger, basketId, basket.Items.Count);
        return null;
    }

    [LoggerMessage(
        Level = LogLevel.Error,
        Message = "Failed to update basket for user {UserId} with {ItemCount} item(s)"
    )]
    private static partial void LogUpdateBasketFailed(
        ILogger logger,
        [PIIData] string userId,
        int itemCount
    );

    public async Task<bool> DeleteBasketAsync(
        [StringSyntax(StringSyntaxAttribute.GuidFormat)] string id
    )
    {
        var database = redis.GetDatabase();
        await database.SortedSetRemoveAsync(ActivityIndexKey, id);
        return await database.KeyDeleteAsync(GetBasketKey(id));
    }

    public async Task<IReadOnlyList<CustomerBasket>> GetAbandonedBasketsAsync(
        TimeSpan threshold,
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var database = redis.GetDatabase();
        var cutoff = DateTimeOffset.UtcNow.Subtract(threshold).ToUnixTimeSeconds();

        var candidateIds = await database.SortedSetRangeByScoreAsync(
            ActivityIndexKey,
            double.NegativeInfinity,
            cutoff
        );

        if (candidateIds.Length == 0)
        {
            return [];
        }

        var abandoned = new List<CustomerBasket>();

        foreach (var member in candidateIds)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var id = member.ToString();
            if (string.IsNullOrEmpty(id))
            {
                continue;
            }

            var basket = await GetBasketAsync(id);
            if (basket is null || basket.Items.Count == 0 || basket.RemindedAtUtc is not null)
            {
                await database.SortedSetRemoveAsync(ActivityIndexKey, id);
                continue;
            }

            abandoned.Add(basket);
        }

        return abandoned;
    }

    public async Task MarkReminderSentAsync(
        [StringSyntax(StringSyntaxAttribute.GuidFormat)] string id,
        DateTime remindedAtUtc,
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var basket = await GetBasketAsync(id);
        if (basket is null)
        {
            var database = redis.GetDatabase();
            await database.SortedSetRemoveAsync(ActivityIndexKey, id);
            return;
        }

        basket.MarkReminderSent(remindedAtUtc);
        await CreateOrUpdateBasketAsync(basket);
    }

    private static RedisKey GetBasketKey(string userId)
    {
        return $"basket:{userId}";
    }

    internal sealed record BasketItemSnapshot(string Id, int Quantity);

    internal sealed record CustomerBasketSnapshot(
        string Id,
        IReadOnlyList<BasketItemSnapshot> Items,
        string? FullName = null,
        string? Email = null,
        DateTime? LastActivityAtUtc = null,
        DateTime? RemindedAtUtc = null
    );
}

[JsonSerializable(typeof(BasketRepository.CustomerBasketSnapshot))]
[JsonSourceGenerationOptions(
    PropertyNameCaseInsensitive = true,
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase
)]
internal sealed partial class BasketSerializationContext : JsonSerializerContext;
