using System.Text.Json;
using StackExchange.Redis;

namespace BookWorm.Basket.Infrastructure.Repositories;

internal sealed class WishlistRepository(
    ILogger<WishlistRepository> logger,
    IConnectionMultiplexer redis
) : IWishlistRepository
{
    public async Task<CustomerWishlist?> GetWishlistAsync(
        [StringSyntax(StringSyntaxAttribute.GuidFormat)] string id
    )
    {
        var database = redis.GetDatabase();
        var data = await database.StringGetAsync(GetWishlistKey(id));

        if (data.IsNullOrEmpty || (byte[]?)data is not { } bytes)
        {
            return null;
        }

        var snapshot = JsonSerializer.Deserialize(
            bytes,
            WishlistSerializationContext.Default.CustomerWishlistSnapshot
        );

        return snapshot is null
            ? null
            : CustomerWishlist.Rehydrate(
                snapshot.Id,
                [.. snapshot.Items.Select(i => new WishlistItem(i.BookId, i.AddedAt))]
            );
    }

    public async Task<bool> SaveWishlistAsync(CustomerWishlist wishlist)
    {
        var database = redis.GetDatabase();
        var snapshot = new CustomerWishlistSnapshot(
            (string)wishlist.Id,
            [.. wishlist.Items.Select(i => new WishlistItemSnapshot(i.BookId, i.AddedAt))]
        );

        var json = JsonSerializer.Serialize(
            snapshot,
            WishlistSerializationContext.Default.CustomerWishlistSnapshot
        );

        // Wishlists are long-lived customer preferences, so no TTL is applied.
        var saved = await database.StringSetAsync(GetWishlistKey((string)wishlist.Id), json);

        if (!saved)
        {
            logger.LogError("[{Repository}] Failed to save wishlist", nameof(WishlistRepository));
        }

        return saved;
    }

    private static RedisKey GetWishlistKey(string userId)
    {
        return $"wishlist:{userId}";
    }

    internal sealed record WishlistItemSnapshot(string BookId, DateTime AddedAt);

    internal sealed record CustomerWishlistSnapshot(
        string Id,
        IReadOnlyList<WishlistItemSnapshot> Items
    );
}

[JsonSerializable(typeof(WishlistRepository.CustomerWishlistSnapshot))]
[JsonSourceGenerationOptions(
    PropertyNameCaseInsensitive = true,
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase
)]
internal sealed partial class WishlistSerializationContext : JsonSerializerContext;
