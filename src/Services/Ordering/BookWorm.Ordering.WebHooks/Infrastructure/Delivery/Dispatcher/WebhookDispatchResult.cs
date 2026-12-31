namespace BookWorm.Ordering.WebHooks.Infrastructure.Delivery.Dispatcher;

public sealed record WebhookDispatchResult(
    bool Succeeded,
    int? StatusCode = null,
    string? Error = null,
    bool IsRetryable = true
)
{
    public static bool IsRetryableStatusCode(int statusCode)
    {
        return statusCode
            is StatusCodes.Status408RequestTimeout
                or StatusCodes.Status429TooManyRequests
                or < StatusCodes.Status400BadRequest
                or >= StatusCodes.Status500InternalServerError;
    }
}
