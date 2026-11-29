using System.Text.Json;
using StackExchange.Redis;

namespace BookWorm.Basket.Infrastructure.Repositories;

internal sealed class BasketRepository(
    ILogger<BasketRepository> logger,
    IConnectionMultiplexer redis
) : IBasketRepository
{
    private const string CompareAndSetScript = """
        local current = redis.call('GET', KEYS[1])
        if not current then
            if tonumber(ARGV[1]) == 0 then
                redis.call('SET', KEYS[1], ARGV[2], 'EX', tonumber(ARGV[3]))
                return 1
            end
            return 0
        end
        local currentVersion = tonumber(string.match(current, '"rowVersion"%s*:%s*(%d+)')) or 0
        if currentVersion ~= tonumber(ARGV[1]) then
            return 0
        end
        redis.call('SET', KEYS[1], ARGV[2], 'EX', tonumber(ARGV[3]))
        return 1
        """;

    private static readonly TimeSpan _basketTtl = TimeSpan.FromDays(30);

    public async Task<CustomerBasket?> GetBasketAsync(
        [StringSyntax(StringSyntaxAttribute.GuidFormat)] string id
    )
    {
        var database = redis.GetDatabase();
        var data = await database.StringGetAsync(GetBasketKey(id));

        return data.IsNullOrEmpty || (byte[]?)data is not { } bytes
            ? null
            : JsonSerializer.Deserialize(bytes, BasketSerializationContext.Default.CustomerBasket);
    }

    public async Task<CustomerBasket?> CreateOrUpdateBasketAsync(CustomerBasket basket)
    {
        var database = redis.GetDatabase();
        var expectedVersion = basket.RowVersion;
        basket.RowVersion = expectedVersion + 1;
        basket.LastModifiedAt = DateTime.UtcNow;

        var json = JsonSerializer.Serialize(
            basket,
            BasketSerializationContext.Default.CustomerBasket
        );

        var result = (int)
            await database.ScriptEvaluateAsync(
                CompareAndSetScript,
                [GetBasketKey((string)basket.Id)],
                [expectedVersion, json, (long)_basketTtl.TotalSeconds]
            );

        if (result == 1)
        {
            return await GetBasketAsync((string)basket.Id);
        }

        basket.RowVersion = expectedVersion;
        logger.LogWarning(
            "[{Repository}] Concurrency conflict updating basket {BasketId} at version {ExpectedVersion}",
            nameof(BasketRepository),
            basket.Id,
            expectedVersion
        );
        throw new BasketDomainException(
            $"Basket '{basket.Id}' was modified or deleted by another request."
        );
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
}

[JsonSerializable(typeof(CustomerBasket))]
[JsonSourceGenerationOptions(
    PropertyNameCaseInsensitive = true,
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase
)]
internal sealed partial class BasketSerializationContext : JsonSerializerContext;
