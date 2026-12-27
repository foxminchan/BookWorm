using System.Text.Json;
using BookWorm.Chassis.Logging;
using StackExchange.Redis;

namespace BookWorm.Basket.Infrastructure.Repositories;

internal sealed partial class WishlistRepository(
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
                [.. snapshot.Items.Select(i => new WishlistItem(i.BookId, i.AddedAt))],
                snapshot.FullName,
                snapshot.Email
            );
    }

    public async Task<bool> SaveWishlistAsync(CustomerWishlist wishlist)
    {
        var database = redis.GetDatabase();
        var userId = (string)wishlist.Id;
        var existing = await GetWishlistAsync(userId);
        var snapshot = new CustomerWishlistSnapshot(
            userId,
            [.. wishlist.Items.Select(i => new WishlistItemSnapshot(i.BookId, i.AddedAt))],
            wishlist.FullName,
            wishlist.Email
        );

        var json = JsonSerializer.Serialize(
            snapshot,
            WishlistSerializationContext.Default.CustomerWishlistSnapshot
        );

        // Wishlists are long-lived customer preferences, so no TTL is applied.
        var saved = await database.StringSetAsync(GetWishlistKey(userId), json);

        if (!saved)
        {
            LogSaveWishlistFailed(logger, userId, wishlist.Items.Count);
            return false;
        }

        var previousBookIds = existing
            ?.Items.Select(i => NormalizeBookId(i.BookId))
            .ToHashSet(StringComparer.Ordinal)
            ?? [];
        var currentBookIds = wishlist
            .Items.Select(i => NormalizeBookId(i.BookId))
            .ToHashSet(StringComparer.Ordinal);

        foreach (var addedBookId in currentBookIds.Except(previousBookIds))
        {
            await database.SetAddAsync(GetBookIndexKey(addedBookId), userId);
        }

        foreach (var removedBookId in previousBookIds.Except(currentBookIds))
        {
            await database.SetRemoveAsync(GetBookIndexKey(removedBookId), userId);
        }

        return true;
    }

    public async Task<IReadOnlyList<CustomerWishlist>> GetWishlistsByBookIdAsync(
        [StringSyntax(StringSyntaxAttribute.GuidFormat)] string bookId,
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var database = redis.GetDatabase();
        var normalizedBookId = NormalizeBookId(bookId);
        var memberIds = await database.SetMembersAsync(GetBookIndexKey(normalizedBookId));

        if (memberIds.Length == 0)
        {
            return [];
        }

        var wishlists = new List<CustomerWishlist>();

        foreach (var member in memberIds)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var userId = member.ToString();
            if (string.IsNullOrEmpty(userId))
            {
                continue;
            }

            var wishlist = await GetWishlistAsync(userId);
            if (wishlist is null || !wishlist.Contains(bookId))
            {
                await database.SetRemoveAsync(GetBookIndexKey(normalizedBookId), userId);
                continue;
            }

            wishlists.Add(wishlist);
        }

        return wishlists;
    }

    private static string NormalizeBookId(string bookId)
    {
        return bookId.ToLowerInvariant();
    }

    private static RedisKey GetWishlistKey(string userId)
    {
        return $"wishlist:{userId}";
    }

    private static RedisKey GetBookIndexKey(string normalizedBookId)
    {
        return $"wishlist:book:{normalizedBookId}";
    }

    [LoggerMessage(
        Level = LogLevel.Error,
        Message = "Failed to save wishlist for user {UserId} with {ItemCount} item(s)"
    )]
    private static partial void LogSaveWishlistFailed(
        ILogger logger,
        [PIIData] string userId,
        int itemCount
    );

    internal sealed record WishlistItemSnapshot(string BookId, DateTime AddedAt);

    internal sealed record CustomerWishlistSnapshot(
        string Id,
        IReadOnlyList<WishlistItemSnapshot> Items,
        string? FullName = null,
        string? Email = null
    );
}

[JsonSerializable(typeof(WishlistRepository.CustomerWishlistSnapshot))]
[JsonSourceGenerationOptions(
    PropertyNameCaseInsensitive = true,
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase
)]
internal sealed partial class WishlistSerializationContext : JsonSerializerContext;
