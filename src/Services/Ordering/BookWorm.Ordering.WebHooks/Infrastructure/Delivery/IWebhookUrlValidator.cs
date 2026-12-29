namespace BookWorm.Ordering.WebHooks.Infrastructure.Delivery;

internal sealed record WebhookUrlValidationResult(bool IsValid, string? Error = null)
{
    public static WebhookUrlValidationResult Success() => new(true);

    public static WebhookUrlValidationResult Failure(string error) => new(false, error);
}

internal interface IWebhookUrlValidator
{
    Task<WebhookUrlValidationResult> ValidateAsync(
        string url,
        CancellationToken cancellationToken = default
    );
}
