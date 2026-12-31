namespace BookWorm.Ordering.WebHooks.Infrastructure.Delivery;

public sealed class WebhookDeliveryException : Exception
{
    public WebhookDeliveryException(string message, int? statusCode = null, bool isRetryable = true)
        : base(message)
    {
        StatusCode = statusCode;
        IsRetryable = isRetryable;
    }

    public WebhookDeliveryException(
        string message,
        Exception innerException,
        int? statusCode = null,
        bool isRetryable = true
    )
        : base(message, innerException)
    {
        StatusCode = statusCode;
        IsRetryable = isRetryable;
    }

    public int? StatusCode { get; }

    public bool IsRetryable { get; }
}
