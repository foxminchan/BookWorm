using BookWorm.Basket.Infrastructure.Serialization;
using StackExchange.Redis;

namespace BookWorm.Basket.Infrastructure.Repositories;

internal sealed class BasketRepository(
    ILogger<BasketRepository> logger,
    IConnectionMultiplexer redis
) : IBasketRepository
{
    private const string ActivityIndexKey = "basket:activity";
    private static readonly RedisKey _basketKeyPrefix = "basket:"u8.ToArray();
    private static readonly TimeSpan _basketTtl = TimeSpan.FromDays(30);

    public async Task<CustomerBasket?> GetBasketAsync(
        [StringSyntax(StringSyntaxAttribute.GuidFormat)] string id,
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var database = redis.GetDatabase();
        var data = await database.StringGetAsync(GetBasketKey(id));

        return RehydrateBasket(data);
    }

    public async Task<CustomerBasket?> CreateOrUpdateBasketAsync(
        CustomerBasket basket,
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var database = redis.GetDatabase();
        var snapshot = BasketSnapshotSerializer.ToSnapshot(basket);
        var basketId = snapshot.Id;
        var lastActivityAtUtc = snapshot.LastActivityAtUtc!.Value;

        var json = BasketSnapshotSerializer.Serialize(snapshot);

        var batch = database.CreateBatch();
        var setTask = batch.StringSetAsync(GetBasketKey(basketId), json, _basketTtl);
        var indexTask =
            basket.RemindedAtUtc is null && basket.Items.Count > 0
                ? batch.SortedSetAddAsync(
                    ActivityIndexKey,
                    basketId,
                    new DateTimeOffset(
                        DateTime.SpecifyKind(lastActivityAtUtc, DateTimeKind.Utc)
                    ).ToUnixTimeSeconds()
                )
                : batch.SortedSetRemoveAsync(ActivityIndexKey, basketId);

        batch.Execute();
        await Task.WhenAll(setTask, indexTask);

        if (await setTask)
        {
            return basket;
        }

        logger.LogError(
            "Failed to update basket for user {UserId} with {ItemCount} item(s)",
            basketId,
            basket.Items.Count
        );
        return null;
    }

    public async Task<bool> DeleteBasketAsync(
        [StringSyntax(StringSyntaxAttribute.GuidFormat)] string id,
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var database = redis.GetDatabase();
        var batch = database.CreateBatch();
        var removeIndexTask = batch.SortedSetRemoveAsync(ActivityIndexKey, id);
        var deleteKeyTask = batch.KeyDeleteAsync(GetBasketKey(id));
        batch.Execute();

        await Task.WhenAll(removeIndexTask, deleteKeyTask);
        return await deleteKeyTask;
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

        var ids = candidateIds
            .Select(member => member.ToString())
            .Where(id => !string.IsNullOrEmpty(id))
            .ToArray();

        if (ids.Length == 0)
        {
            return [];
        }

        var batch = database.CreateBatch();
        var getTasks = ids.Select(id => batch.StringGetAsync(GetBasketKey(id))).ToArray();
        batch.Execute();
        var values = await Task.WhenAll(getTasks);

        var abandoned = new List<CustomerBasket>();
        var staleMembers = new List<RedisValue>();

        for (var i = 0; i < ids.Length; i++)
        {
            var basket = RehydrateBasket(values[i]);
            if (basket is null || basket.Items.Count == 0 || basket.RemindedAtUtc is not null)
            {
                staleMembers.Add(ids[i]);
                continue;
            }

            abandoned.Add(basket);
        }

        if (staleMembers.Count > 0)
        {
            await database.SortedSetRemoveAsync(ActivityIndexKey, [.. staleMembers]);
        }

        return abandoned;
    }

    public async Task MarkReminderSentAsync(
        [StringSyntax(StringSyntaxAttribute.GuidFormat)] string id,
        DateTime remindedAtUtc,
        CancellationToken cancellationToken = default
    )
    {
        const int maxRetries = 5;
        var database = redis.GetDatabase();
        var key = GetBasketKey(id);

        for (var attempt = 0; attempt < maxRetries; attempt++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var existingData = await database.StringGetAsync(key);
            var basket = RehydrateBasket(existingData);
            if (basket is null || basket.RemindedAtUtc is not null)
            {
                await database.SortedSetRemoveAsync(ActivityIndexKey, id);
                return;
            }

            basket.MarkReminderSent(remindedAtUtc);

            var snapshot = BasketSnapshotSerializer.ToSnapshot(basket);
            var updatedJson = BasketSnapshotSerializer.Serialize(snapshot);

            var tran = database.CreateTransaction();
            tran.AddCondition(Condition.StringEqual(key, existingData));
            _ = tran.StringSetAsync(key, updatedJson, _basketTtl);
            _ = tran.SortedSetRemoveAsync(ActivityIndexKey, id);

            if (await tran.ExecuteAsync())
            {
                return;
            }
        }

        logger.LogWarning(
            "Failed to mark reminder sent for basket {BasketId} after {MaxRetries} optimistic concurrency attempts",
            id,
            maxRetries
        );
    }

    private static CustomerBasket? RehydrateBasket(RedisValue data)
    {
        return data.IsNullOrEmpty || (byte[]?)data is not { } bytes
            ? null
            : BasketSnapshotSerializer.Rehydrate(bytes);
    }

    private static RedisKey GetBasketKey(string userId)
    {
        return _basketKeyPrefix.Append(userId);
    }
}
