namespace BookWorm.Ordering.WebHooks.Infrastructure.Delivery.Validation;

internal sealed record WebhookUrlValidationResult(
    bool IsValid,
    string? Error = null,
    bool IsRetryable = false
)
{
    public static WebhookUrlValidationResult Success() => new(true);

    public static WebhookUrlValidationResult Failure(string error) =>
        new(false, error, IsRetryable: false);

    public static WebhookUrlValidationResult TransientFailure(string error) =>
        new(false, error, IsRetryable: true);
}
