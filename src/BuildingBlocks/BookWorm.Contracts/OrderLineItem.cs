using System.Text.Json;
using System.Text.Json.Serialization;

namespace BookWorm.Contracts;

/// <summary>
///     Represents a book line item and its ordered quantity carried across integration contracts.
/// </summary>
/// <param name="BookId">The unique identifier of the book.</param>
/// <param name="Quantity">The ordered quantity for the book.</param>
public sealed record OrderLineItem(Guid BookId, int Quantity);

public static class OrderLineItemSerializer
{
    /// <summary>
    ///     Serializes a collection of <see cref="OrderLineItem" /> values to a JSON string using web defaults.
    /// </summary>
    /// <param name="items">The order line items to serialize.</param>
    /// <returns>A JSON array string representing <paramref name="items" />.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="items" /> is <see langword="null" />.</exception>
    public static string Serialize(IEnumerable<OrderLineItem> items)
    {
        ArgumentNullException.ThrowIfNull(items);
        var list = items as IReadOnlyList<OrderLineItem> ?? [.. items];
        return JsonSerializer.Serialize(
            list,
            OrderLineItemSerializationContext.Default.IReadOnlyListOrderLineItem
        );
    }

    /// <summary>
    ///     Deserializes a JSON array string into a read-only list of <see cref="OrderLineItem" /> values.
    /// </summary>
    /// <param name="itemsJson">The JSON payload to deserialize, or <see langword="null" />/whitespace for an empty list.</param>
    /// <returns>
    ///     The deserialized <see cref="OrderLineItem" /> list, or an empty list when <paramref name="itemsJson" /> is
    ///     <see langword="null" />, empty, whitespace, or deserializes to <see langword="null" />.
    /// </returns>
    /// <exception cref="JsonException">
    ///     Thrown when <paramref name="itemsJson" /> is not valid JSON matching a list of <see cref="OrderLineItem" />.
    /// </exception>
    public static IReadOnlyList<OrderLineItem> Deserialize(string? itemsJson)
    {
        if (string.IsNullOrWhiteSpace(itemsJson))
        {
            return [];
        }

        return JsonSerializer.Deserialize(
            itemsJson,
            OrderLineItemSerializationContext.Default.IReadOnlyListOrderLineItem
        ) ?? [];
    }
}

[JsonSerializable(typeof(OrderLineItem))]
[JsonSerializable(typeof(IReadOnlyList<OrderLineItem>))]
[JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
internal sealed partial class OrderLineItemSerializationContext : JsonSerializerContext;
