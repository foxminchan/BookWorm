using System.Text.Json;
using StackExchange.Redis;

namespace BookWorm.Basket.Infrastructure.Repositories;

internal sealed class BasketRepository(
    ILogger<BasketRepository> logger,
    IConnectionMultiplexer redis
) : IBasketRepository
{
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
                [.. snapshot.Items.Select(i => new BasketItem(i.Id, i.Quantity))]
            );
    }

    public async Task<CustomerBasket?> CreateOrUpdateBasketAsync(CustomerBasket basket)
    {
        var database = redis.GetDatabase();
        var snapshot = new CustomerBasketSnapshot(
            (string)basket.Id,
            [.. basket.Items.Select(i => new BasketItemSnapshot(i.Id!, i.Quantity))]
        );

        var json = JsonSerializer.Serialize(
            snapshot,
            BasketSerializationContext.Default.CustomerBasketSnapshot
        );

        var created = await database.StringSetAsync(
            GetBasketKey((string)basket.Id),
            json,
            _basketTtl
        );

        if (created)
        {
            return await GetBasketAsync((string)basket.Id);
        }

        logger.LogError("[{Repository}] Failed to update basket", nameof(BasketRepository));
        return null;
    }

    public async Task<bool> DeleteBasketAsync(
        [StringSyntax(StringSyntaxAttribute.GuidFormat)] string id
    )
    {
        var database = redis.GetDatabase();
        return await database.KeyDeleteAsync(GetBasketKey(id));
    }

    private static RedisKey GetBasketKey(string userId)
    {
        return $"basket:{userId}";
    }

    internal sealed record BasketItemSnapshot(string Id, int Quantity);

    internal sealed record CustomerBasketSnapshot(
        string Id,
        IReadOnlyList<BasketItemSnapshot> Items
    );
}

[JsonSerializable(typeof(BasketRepository.CustomerBasketSnapshot))]
[JsonSourceGenerationOptions(
    PropertyNameCaseInsensitive = true,
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase
)]
internal sealed partial class BasketSerializationContext : JsonSerializerContext;
