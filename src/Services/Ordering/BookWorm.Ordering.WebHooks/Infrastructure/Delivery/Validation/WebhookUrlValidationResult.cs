namespace BookWorm.Ordering.WebHooks.Infrastructure.Delivery.Validation;

internal sealed record WebhookUrlValidationResult(bool IsValid, string? Error = null)
{
    public static WebhookUrlValidationResult Success()
    {
        return new(true);
    }

    public static WebhookUrlValidationResult Failure(string error)
    {
        return new(false, error);
    }
}
