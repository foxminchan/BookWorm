using Microsoft.Extensions.AI;

namespace BookWorm.Chassis.AI.Decisions.Abstractions;

public sealed class DecisionOptions
{
    public string? ModelId { get; private init; }

    private Func<IDecisionClient, object?>? RawRepresentationFactory { get; init; }

    private AdditionalPropertiesDictionary? AdditionalProperties { get; init; }

    public DecisionOptions Clone()
    {
        return new()
        {
            ModelId = ModelId,
            RawRepresentationFactory = RawRepresentationFactory,
            AdditionalProperties = AdditionalProperties is null
                ? null
                : new AdditionalPropertiesDictionary([]),
        };
    }
}

public sealed class DecisionClientException(
    string? message,
    Exception? innerException,
    bool isTransient = false
) : Exception(message, innerException)
{
    public bool IsTransient { get; } = isTransient;
}
