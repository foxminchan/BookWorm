using System.Text.Json;

namespace BookWorm.Basket.Infrastructure.Serialization;

internal sealed record BasketItemSnapshot(string Id, int Quantity);

internal sealed record CustomerBasketSnapshot(
    string Id,
    IReadOnlyList<BasketItemSnapshot> Items,
    string? FullName = null,
    string? Email = null,
    DateTime? LastActivityAtUtc = null,
    DateTime? RemindedAtUtc = null
);

internal static class BasketSnapshotSerializer
{
    public static CustomerBasketSnapshot ToSnapshot(CustomerBasket basket)
    {
        var lastActivityAtUtc = basket.LastActivityAtUtc ?? DateTime.UtcNow;

        return new(
            (string)basket.Id,
            [
                .. basket.Items.Select(i => new BasketItemSnapshot(
                    i.Id.Value.ToString("D"),
                    i.Quantity
                )),
            ],
            basket.FullName,
            basket.Email,
            lastActivityAtUtc,
            basket.RemindedAtUtc
        );
    }

    public static byte[] Serialize(CustomerBasketSnapshot snapshot)
    {
        return JsonSerializer.SerializeToUtf8Bytes(
            snapshot,
            BasketSerializationContext.Default.CustomerBasketSnapshot
        );
    }

    public static CustomerBasket? Rehydrate(byte[] bytes)
    {
        var snapshot = JsonSerializer.Deserialize(
            bytes,
            BasketSerializationContext.Default.CustomerBasketSnapshot
        );

        return snapshot is null
            ? null
            : CustomerBasket.Rehydrate(
                snapshot.Id,
                [
                    .. snapshot.Items.Select(i => new BasketItem(
                        BookId.From(Guid.Parse(i.Id)),
                        i.Quantity
                    )),
                ],
                snapshot.FullName,
                snapshot.Email,
                snapshot.LastActivityAtUtc,
                snapshot.RemindedAtUtc
            );
    }
}

[JsonSerializable(typeof(CustomerBasketSnapshot))]
[JsonSourceGenerationOptions(
    PropertyNameCaseInsensitive = true,
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase
)]
internal sealed partial class BasketSerializationContext : JsonSerializerContext;
