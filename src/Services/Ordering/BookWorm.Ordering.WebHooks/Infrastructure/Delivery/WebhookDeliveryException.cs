namespace BookWorm.Ordering.WebHooks.Infrastructure.Delivery;

internal sealed class WebhookDeliveryException : Exception
{
    public WebhookDeliveryException(string message, int? statusCode = null)
        : base(message)
    {
        StatusCode = statusCode;
    }

    public WebhookDeliveryException(
        string message,
        Exception innerException,
        int? statusCode = null
    )
        : base(message, innerException)
    {
        StatusCode = statusCode;
    }

    public int? StatusCode { get; }
}
