namespace BookWorm.Ordering.WebHooks.Infrastructure.Delivery.Validation;

internal interface IWebhookUrlValidator
{
    Task<WebhookUrlValidationResult> ValidateAsync(
        string url,
        CancellationToken cancellationToken = default
    );
}
