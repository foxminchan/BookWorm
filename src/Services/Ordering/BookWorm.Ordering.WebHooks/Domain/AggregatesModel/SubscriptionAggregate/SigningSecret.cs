using Vogen;

namespace BookWorm.Ordering.WebHooks.Domain.AggregatesModel.SubscriptionAggregate;

[ValueObject<string>(Conversions.SystemTextJson, typeof(WebHooksDomainException))]
public readonly partial struct SigningSecret
{
    public override string ToString()
    {
        return "***";
    }

    public string ToString(IFormatProvider? provider)
    {
        return "***";
    }

    private static string NormalizeInput(string input)
    {
        return input.Trim();
    }

    private static Validation Validate(string value)
    {
        return string.IsNullOrWhiteSpace(value)
            ? Validation.Invalid("signingSecret is required.")
            : Validation.Ok;
    }
}
