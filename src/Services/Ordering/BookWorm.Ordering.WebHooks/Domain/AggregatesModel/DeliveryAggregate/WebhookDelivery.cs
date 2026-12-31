namespace BookWorm.Ordering.WebHooks.Domain.AggregatesModel.DeliveryAggregate;

public sealed class WebhookDelivery() : AuditableEntity<WebhookDeliveryId>, IAggregateRoot
{
    /// <summary>
    ///     Initializes a new <see cref="WebhookDelivery" /> instance in the pending state.
    /// </summary>
    /// <param name="subscriptionId">The target subscription identifier.</param>
    /// <param name="eventId">The integration event identifier used for deduplication.</param>
    /// <param name="eventType">The webhook event type name.</param>
    /// <param name="payload">The serialized JSON payload to deliver.</param>
    public WebhookDelivery(
        WebhookSubscriptionId subscriptionId,
        string eventId,
        string eventType,
        string payload
    )
        : this()
    {
        Id = WebhookDeliveryId.From(Guid.CreateVersion7());
        SubscriptionId = subscriptionId;
        EventId = !string.IsNullOrWhiteSpace(eventId)
            ? eventId.Trim()
            : throw new WebHooksDomainException("EventId is required.");
        EventType = !string.IsNullOrWhiteSpace(eventType)
            ? eventType.Trim().ToLowerInvariant()
            : throw new WebHooksDomainException("EventType is required.");
        Payload = !string.IsNullOrWhiteSpace(payload)
            ? payload
            : throw new WebHooksDomainException("Payload is required.");
        Status = WebhookDeliveryStatus.Pending;
    }

    public WebhookSubscriptionId SubscriptionId { get; private set; }

    public string EventId { get; private set; } = string.Empty;

    public string EventType { get; private set; } = string.Empty;

    public string Payload { get; private set; } = string.Empty;

    public WebhookDeliveryStatus Status { get; private set; } = WebhookDeliveryStatus.Pending;

    public int AttemptCount { get; private set; }

    public int? LastResponseStatusCode { get; private set; }

    public string? LastError { get; private set; }

    public DateTime? DeliveredAt { get; private set; }

    /// <summary>
    ///     Marks the delivery as succeeded and records the HTTP status code and completion timestamp.
    /// </summary>
    /// <param name="statusCode">The HTTP response status code returned by the partner endpoint.</param>
    /// <param name="utcNow">The UTC timestamp when delivery succeeded.</param>
    public void MarkSucceeded(int statusCode, DateTime utcNow)
    {
        AttemptCount++;
        Status = WebhookDeliveryStatus.Succeeded;
        LastResponseStatusCode = statusCode;
        LastError = null;
        DeliveredAt = utcNow;
    }

    /// <summary>
    ///     Records a failed delivery attempt while remaining eligible for retry.
    /// </summary>
    /// <param name="statusCode">The HTTP response status code, if a response was received.</param>
    /// <param name="error">The failure reason or error message.</param>
    public void MarkAttemptFailed(int? statusCode, string? error)
    {
        AttemptCount++;
        Status = WebhookDeliveryStatus.Failed;
        LastResponseStatusCode = statusCode;
        LastError = TruncateError(error);
    }

    /// <summary>
    ///     Marks the delivery as dead-lettered after exhausting retries, encountering a non-retryable failure, or when the
    ///     subscription is inactive.
    /// </summary>
    /// <param name="statusCode">The final HTTP response status code, if a response was received.</param>
    /// <param name="error">The final failure reason or error message.</param>
    public void MarkDeadLettered(int? statusCode, string? error)
    {
        AttemptCount++;
        Status = WebhookDeliveryStatus.DeadLettered;
        LastResponseStatusCode = statusCode;
        LastError = TruncateError(error);
    }

    /// <summary>
    ///     Resets the delivery status to pending and clears the last error for manual replay.
    /// </summary>
    public void ResetForReplay()
    {
        if (Status is not (WebhookDeliveryStatus.Failed or WebhookDeliveryStatus.DeadLettered))
        {
            throw new WebHooksDomainException(
                $"Only failed or dead-lettered deliveries can be replayed (current status: {Status})."
            );
        }

        Status = WebhookDeliveryStatus.Pending;
        LastError = null;
        DeliveredAt = null;
    }

    private static string? TruncateError(string? error)
    {
        if (string.IsNullOrWhiteSpace(error))
        {
            return null;
        }

        const int maxErrorLength = 1000;
        return error.Length <= maxErrorLength ? error : error[..maxErrorLength];
    }
}
