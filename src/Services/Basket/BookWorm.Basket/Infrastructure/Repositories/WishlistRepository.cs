using System.Text.Json;
using StackExchange.Redis;

namespace BookWorm.Basket.Infrastructure.Repositories;

internal sealed class WishlistRepository(IConnectionMultiplexer redis) : IWishlistRepository
{
    public async Task<CustomerWishlist?> GetWishlistAsync(
        [StringSyntax(StringSyntaxAttribute.GuidFormat)] string id
    )
    {
        var database = redis.GetDatabase();
        var data = await database.StringGetAsync(GetWishlistKey(id));

        return RehydrateWishlist(data);
    }

    public async Task<bool> SaveWishlistAsync(CustomerWishlist wishlist)
    {
        var database = redis.GetDatabase();
        var userId = (string)wishlist.Id;
        var snapshot = new CustomerWishlistSnapshot(
            userId,
            [.. wishlist.Items.Select(i => new WishlistItemSnapshot(i.BookId, i.AddedAt))],
            wishlist.FullName,
            wishlist.Email
        );

        var json = JsonSerializer.SerializeToUtf8Bytes(
            snapshot,
            WishlistSerializationContext.Default.CustomerWishlistSnapshot
        );

        // Wishlists are long-lived customer preferences, so no TTL is applied.
        var previousData = await database.StringSetAndGetAsync(GetWishlistKey(userId), json);
        var existing = RehydrateWishlist(previousData);

        var previousBookIds = existing
            ?.Items.Select(i => NormalizeBookId(i.BookId))
            .ToHashSet(StringComparer.Ordinal)
            ?? [];
        var currentBookIds = wishlist
            .Items.Select(i => NormalizeBookId(i.BookId))
            .ToHashSet(StringComparer.Ordinal);

        var addedBookIds = currentBookIds.Except(previousBookIds).ToArray();
        var removedBookIds = previousBookIds.Except(currentBookIds).ToArray();

        if (addedBookIds.Length <= 0 && removedBookIds.Length <= 0)
        {
            return true;
        }

        var batch = database.CreateBatch();
        List<Task> indexTasks =
        [
            with(addedBookIds.Length + removedBookIds.Length),
            .. addedBookIds.Select(addedBookId =>
                batch.SetAddAsync(GetBookIndexKey(addedBookId), userId)
            ),
            .. removedBookIds.Select(removedBookId =>
                batch.SetRemoveAsync(GetBookIndexKey(removedBookId), userId)
            ),
        ];

        batch.Execute();
        await Task.WhenAll(indexTasks);

        return true;
    }

    public async Task<bool> UpdateWishlistAsync(
        [StringSyntax(StringSyntaxAttribute.GuidFormat)] string id,
        Func<CustomerWishlist?, CustomerWishlist?> mutate,
        CancellationToken cancellationToken = default
    )
    {
        const int maxRetries = 5;
        var database = redis.GetDatabase();
        var key = GetWishlistKey(id);

        for (var attempt = 0; attempt < maxRetries; attempt++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var existingData = await database.StringGetAsync(key);
            var existing = RehydrateWishlist(existingData);
            var updated = mutate(existing);

            if (updated is null)
            {
                return true;
            }

            var userId = (string)updated.Id;
            var snapshot = new CustomerWishlistSnapshot(
                userId,
                [.. updated.Items.Select(i => new WishlistItemSnapshot(i.BookId, i.AddedAt))],
                updated.FullName,
                updated.Email
            );
            var json = JsonSerializer.SerializeToUtf8Bytes(
                snapshot,
                WishlistSerializationContext.Default.CustomerWishlistSnapshot
            );

            var previousBookIds = existing
                ?.Items.Select(i => NormalizeBookId(i.BookId))
                .ToHashSet(StringComparer.Ordinal)
                ?? [];
            var currentBookIds = updated
                .Items.Select(i => NormalizeBookId(i.BookId))
                .ToHashSet(StringComparer.Ordinal);

            var addedBookIds = currentBookIds.Except(previousBookIds).ToArray();
            var removedBookIds = previousBookIds.Except(currentBookIds).ToArray();

            var tran = database.CreateTransaction();
            tran.AddCondition(
                existingData.IsNull
                    ? Condition.KeyNotExists(key)
                    : Condition.StringEqual(key, existingData)
            );
            _ = tran.StringSetAsync(key, json);

            foreach (var addedBookId in addedBookIds)
            {
                _ = tran.SetAddAsync(GetBookIndexKey(addedBookId), userId);
            }

            foreach (var removedBookId in removedBookIds)
            {
                _ = tran.SetRemoveAsync(GetBookIndexKey(removedBookId), userId);
            }

            if (await tran.ExecuteAsync())
            {
                return true;
            }
        }

        return false;
    }

    public async Task<IReadOnlyList<CustomerWishlist>> GetWishlistsByBookIdAsync(
        [StringSyntax(StringSyntaxAttribute.GuidFormat)] string bookId,
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var database = redis.GetDatabase();
        var normalizedBookId = NormalizeBookId(bookId);
        var bookIndexKey = GetBookIndexKey(normalizedBookId);
        var memberIds = await database.SetMembersAsync(bookIndexKey);

        if (memberIds.Length == 0)
        {
            return [];
        }

        var userIds = memberIds
            .Select(member => member.ToString())
            .Where(userId => !string.IsNullOrEmpty(userId))
            .ToArray();

        if (userIds.Length == 0)
        {
            return [];
        }

        var batch = database.CreateBatch();
        var getTasks = userIds
            .Select(userId => batch.StringGetAsync(GetWishlistKey(userId)))
            .ToArray();
        batch.Execute();
        var values = await Task.WhenAll(getTasks);

        var wishlists = new List<CustomerWishlist>();
        var staleMembers = new List<RedisValue>();

        for (var i = 0; i < userIds.Length; i++)
        {
            var wishlist = RehydrateWishlist(values[i]);
            if (wishlist is null || !wishlist.Contains(bookId))
            {
                staleMembers.Add(userIds[i]);
                continue;
            }

            wishlists.Add(wishlist);
        }

        if (staleMembers.Count > 0)
        {
            await database.SetRemoveAsync(bookIndexKey, [.. staleMembers]);
        }

        return wishlists;
    }

    private static CustomerWishlist? RehydrateWishlist(RedisValue data)
    {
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
