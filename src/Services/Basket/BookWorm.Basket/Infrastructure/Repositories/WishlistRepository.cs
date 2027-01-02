using BookWorm.Basket.Infrastructure.Serialization;
using StackExchange.Redis;

namespace BookWorm.Basket.Infrastructure.Repositories;

internal sealed class WishlistRepository(IConnectionMultiplexer redis) : IWishlistRepository
{
    private static readonly RedisKey _wishlistKeyPrefix = "wishlist:"u8.ToArray();
    private static readonly RedisKey _bookIndexKeyPrefix = "wishlist:book:"u8.ToArray();

    public async Task<CustomerWishlist?> GetWishlistAsync(
        [StringSyntax(StringSyntaxAttribute.GuidFormat)] string id,
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var database = redis.GetDatabase();
        var data = await database.StringGetAsync(GetWishlistKey(id));

        return RehydrateWishlist(data);
    }

    public async Task<bool> SaveWishlistAsync(
        CustomerWishlist wishlist,
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var database = redis.GetDatabase();
        var snapshot = WishlistSnapshotSerializer.ToSnapshot(wishlist);
        var userId = snapshot.Id;

        var json = WishlistSnapshotSerializer.Serialize(snapshot);

        // Wishlists are long-lived customer preferences, so no TTL is applied.
        var previousData = await database.StringSetAndGetAsync(GetWishlistKey(userId), json);
        var existing = RehydrateWishlist(previousData);

        var previousBookIds = existing
            ?.Items.Select(i => NormalizeBookId(i.Id.Value.ToString("D")))
            .ToHashSet(StringComparer.Ordinal)
            ?? [];
        var currentBookIds = wishlist
            .Items.Select(i => NormalizeBookId(i.Id.Value.ToString("D")))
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

            var snapshot = WishlistSnapshotSerializer.ToSnapshot(updated);
            var userId = snapshot.Id;
            var json = WishlistSnapshotSerializer.Serialize(snapshot);

            var previousBookIds = existing
                ?.Items.Select(i => NormalizeBookId(i.Id.Value.ToString("D")))
                .ToHashSet(StringComparer.Ordinal)
                ?? [];
            var currentBookIds = updated
                .Items.Select(i => NormalizeBookId(i.Id.Value.ToString("D")))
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

        var parsedBookId = Guid.TryParse(bookId, out var bookGuid)
            ? BookId.From(bookGuid)
            : (BookId?)null;

        for (var i = 0; i < userIds.Length; i++)
        {
            var wishlist = RehydrateWishlist(values[i]);
            if (wishlist is null || parsedBookId is null || !wishlist.Contains(parsedBookId.Value))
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
        return data.IsNullOrEmpty || (byte[]?)data is not { } bytes
            ? null
            : WishlistSnapshotSerializer.Rehydrate(bytes);
    }

    private static string NormalizeBookId(string bookId)
    {
        return bookId.ToLowerInvariant();
    }

    private static RedisKey GetWishlistKey(string userId)
    {
        return _wishlistKeyPrefix.Append(userId);
    }

    private static RedisKey GetBookIndexKey(string normalizedBookId)
    {
        return _bookIndexKeyPrefix.Append(normalizedBookId);
    }
}
