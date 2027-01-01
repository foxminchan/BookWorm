using Vogen;

namespace BookWorm.Ordering.WebHooks.Domain.AggregatesModel.SubscriptionAggregate;

[ValueObject<string>(Conversions.SystemTextJson, typeof(WebHooksDomainException))]
public readonly partial struct WebhookUrl
{
    private static string NormalizeInput(string input)
    {
        return input.Trim();
    }

    private static Validation Validate(string value)
    {
        return string.IsNullOrWhiteSpace(value)
            ? Validation.Invalid("targetUrl is required.")
            : Validation.Ok;
    }
}
