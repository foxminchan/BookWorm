using System.Text.Json.Serialization;

namespace BookWorm.Chassis.AI.Presidio;

internal sealed record AnalyzerRequest(
    [property: JsonPropertyName("text")] string Text,
    [property: JsonPropertyName("language")] string Language = "en"
);

internal sealed record AnalyzerResponse(
    [property: JsonPropertyName("start")] [property: JsonRequired] int Start,
    [property: JsonPropertyName("end")] [property: JsonRequired] int End,
    [property: JsonPropertyName("score")] [property: JsonRequired] double Score,
    [property: JsonPropertyName("entity_type")] [property: JsonRequired] string EntityType
);

internal sealed record AnonymizerRequest(
    [property: JsonPropertyName("text")] string Text,
    [property: JsonPropertyName("analyzer_results")] AnalyzerResponse[] AnalyzerResults,
    [property: JsonPropertyName("anonymizers")]
        IReadOnlyDictionary<string, ReplaceAnonymizer> Anonymizers
);

internal sealed record ReplaceAnonymizer([property: JsonPropertyName("new_value")] string NewValue)
{
    [JsonPropertyName("type")]
    public string Type { get; } = "replace";
}

internal sealed record AnonymizerResponse(
    [property: JsonPropertyName("text")] [property: JsonRequired] string Text
);

[JsonSerializable(typeof(AnalyzerRequest))]
[JsonSerializable(typeof(AnalyzerResponse[]))]
[JsonSerializable(typeof(AnonymizerRequest))]
[JsonSerializable(typeof(AnonymizerResponse))]
internal sealed partial class PresidioSerializationContext : JsonSerializerContext;
