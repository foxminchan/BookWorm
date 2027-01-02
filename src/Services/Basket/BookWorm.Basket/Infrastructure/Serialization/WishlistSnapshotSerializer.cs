using System.Text.Json;

namespace BookWorm.Basket.Infrastructure.Serialization;

internal sealed record WishlistItemSnapshot(string BookId, DateTime AddedAt);

internal sealed record CustomerWishlistSnapshot(
    string Id,
    IReadOnlyList<WishlistItemSnapshot> Items,
    string? FullName = null,
    string? Email = null
);

internal static class WishlistSnapshotSerializer
{
    public static CustomerWishlistSnapshot ToSnapshot(CustomerWishlist wishlist)
    {
        return new(
            (string)wishlist.Id,
            [
                .. wishlist.Items.Select(i => new WishlistItemSnapshot(
                    i.Id.Value.ToString("D"),
                    i.AddedAt
                )),
            ],
            wishlist.FullName,
            wishlist.Email
        );
    }

    public static byte[] Serialize(CustomerWishlistSnapshot snapshot)
    {
        return JsonSerializer.SerializeToUtf8Bytes(
            snapshot,
            WishlistSerializationContext.Default.CustomerWishlistSnapshot
        );
    }

    public static CustomerWishlist? Rehydrate(byte[] bytes)
    {
        var snapshot = JsonSerializer.Deserialize(
            bytes,
            WishlistSerializationContext.Default.CustomerWishlistSnapshot
        );

        return snapshot is null
            ? null
            : CustomerWishlist.Rehydrate(
                snapshot.Id,
                [
                    .. snapshot.Items.Select(i => new WishlistItem(
                        BookId.From(Guid.Parse(i.BookId)),
                        i.AddedAt
                    )),
                ],
                snapshot.FullName,
                snapshot.Email
            );
    }
}

[JsonSerializable(typeof(CustomerWishlistSnapshot))]
[JsonSourceGenerationOptions(
    PropertyNameCaseInsensitive = true,
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase
)]
internal sealed partial class WishlistSerializationContext : JsonSerializerContext;
