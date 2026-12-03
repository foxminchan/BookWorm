using System.Text.Json;
using System.Text.RegularExpressions;
using Match = PactNet.Matchers.Match;

namespace BookWorm.Testing.Pact.Messaging;

internal static partial class PactTypeMatcher
{
    private const string UuidPattern =
        "^[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}$";

    private const string IsoTimestampPattern =
        @"^\d{4}-\d{2}-\d{2}T\d{2}:\d{2}:\d{2}(?:\.\d+)?(?:Z|[+-]\d{2}:\d{2})?$";

    public static object? Create(JsonElement element)
    {
        return element.ValueKind switch
        {
            JsonValueKind.Object => element
                .EnumerateObject()
                .ToDictionary(property => property.Name, property => Create(property.Value)),
            JsonValueKind.Array => CreateArrayMatcher(element),
            JsonValueKind.String => CreateStringMatcher(element.GetString()!),
            JsonValueKind.Number => CreateNumberMatcher(element),
            JsonValueKind.True => Match.Type(true),
            JsonValueKind.False => Match.Type(false),
            JsonValueKind.Null => null,
            JsonValueKind.Undefined => throw new InvalidOperationException(
                "Undefined JSON token in Pact message is not supported."
            ),
            _ => throw new InvalidOperationException(
                $"Unsupported JSON token in Pact message: {element.ValueKind}."
            ),
        };
    }

    private static object CreateArrayMatcher(JsonElement element)
    {
        if (element.GetArrayLength() == 0)
        {
            return Array.Empty<object?>();
        }

        return Match.MinType(Create(element[0])!, 1);
    }

    private static object CreateStringMatcher(string value)
    {
        if (Guid.TryParse(value, out _))
        {
            return Match.Regex(value, UuidPattern);
        }

        if (IsoTimestampRegex().IsMatch(value))
        {
            return Match.Regex(value, IsoTimestampPattern);
        }

        return Match.Type(value);
    }

    private static object CreateNumberMatcher(JsonElement element)
    {
        if (element.TryGetInt32(out var int32))
        {
            return Match.Integer(int32);
        }

        return element.TryGetInt64(out var int64)
            ? Match.Type(int64)
            : Match.Decimal(element.GetDecimal());
    }

    [GeneratedRegex(IsoTimestampPattern)]
    private static partial Regex IsoTimestampRegex();
}
