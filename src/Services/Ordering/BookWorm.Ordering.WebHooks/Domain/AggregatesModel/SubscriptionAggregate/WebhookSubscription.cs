using BookWorm.Ordering.WebHooks.Domain.Events;

namespace BookWorm.Ordering.WebHooks.Domain.AggregatesModel.SubscriptionAggregate;

public sealed class WebhookSubscription() : AuditableEntity<WebhookSubscriptionId>, IAggregateRoot
{
    private readonly List<string> _eventTypes = [];

    /// <summary>
    ///     Initializes a new <see cref="WebhookSubscription" /> instance.
    /// </summary>
    /// <param name="name">The display name of the partner subscription.</param>
    /// <param name="targetUrl">The partner endpoint URL receiving webhook payloads.</param>
    /// <param name="signingSecret">The initial HMAC signing secret.</param>
    /// <param name="eventTypes">The supported order event types to subscribe to.</param>
    /// <param name="isActive">Whether the subscription is active immediately.</param>
    public WebhookSubscription(
        string name,
        string targetUrl,
        string signingSecret,
        IEnumerable<string> eventTypes,
        bool isActive = true
    )
        : this()
    {
        Id = WebhookSubscriptionId.From(Guid.CreateVersion7());
        Name = ValidateRequired(name, nameof(name));
        TargetUrl = ValidateRequired(targetUrl, nameof(targetUrl));
        SigningSecret = ValidateRequired(signingSecret, nameof(signingSecret));
        IsActive = isActive;
        SetEventTypes(eventTypes);
    }

    public string Name { get; private set; } = string.Empty;

    public string TargetUrl { get; private set; } = string.Empty;

    public string SigningSecret { get; private set; } = string.Empty;

    public string? PreviousSigningSecret { get; private set; }

    public DateTime? PreviousSecretExpiresAt { get; private set; }

    public bool IsActive { get; private set; } = true;

    public int ConsecutiveFailureCount { get; private set; }

    public string? DisabledReason { get; private set; }

    public IReadOnlyCollection<string> EventTypes => _eventTypes.AsReadOnly();

    /// <summary>
    ///     Updates the subscription's display name, target URL, subscribed event types, and active state.
    /// </summary>
    /// <param name="name">The updated display name of the partner subscription.</param>
    /// <param name="targetUrl">The updated partner endpoint URL.</param>
    /// <param name="eventTypes">The updated collection of supported event types.</param>
    /// <param name="isActive">Whether the subscription is active.</param>
    /// <returns>The current <see cref="WebhookSubscription" /> instance.</returns>
    public WebhookSubscription Update(
        string name,
        string targetUrl,
        IEnumerable<string> eventTypes,
        bool isActive
    )
    {
        Name = ValidateRequired(name, nameof(name));
        TargetUrl = ValidateRequired(targetUrl, nameof(targetUrl));
        if (!IsActive && isActive)
        {
            ConsecutiveFailureCount = 0;
            DisabledReason = null;
        }

        IsActive = isActive;
        SetEventTypes(eventTypes);
        return this;
    }

    /// <summary>
    ///     Resets the consecutive terminal failure count after a successful (<c>2xx</c>) delivery.
    /// </summary>
    public void RecordDeliverySuccess()
    {
        ConsecutiveFailureCount = 0;
    }

    /// <summary>
    ///     Records a terminal (<see cref="DeliveryAggregate.WebhookDeliveryStatus.DeadLettered" />) delivery failure.
    ///     When an active subscription reaches <paramref name="threshold" />, it is automatically disabled,
    ///     <see cref="DisabledReason" /> is recorded, and <see cref="WebhookSubscriptionAutoDisabledDomainEvent" /> is raised.
    /// </summary>
    /// <param name="threshold">The consecutive terminal failure threshold at which the subscription is disabled.</param>
    /// <param name="reason">The reason for the terminal failure.</param>
    /// <returns>
    ///     <see langword="true" /> if this call transitioned the subscription to disabled; otherwise,
    ///     <see langword="false" />.
    /// </returns>
    public bool RecordTerminalDeliveryFailure(int threshold, string reason)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(threshold, 1);

        ConsecutiveFailureCount++;

        if (!IsActive || ConsecutiveFailureCount < threshold)
        {
            return false;
        }

        var effectiveReason = TruncateReason(
            string.IsNullOrWhiteSpace(reason)
                ? $"Automatically disabled after {ConsecutiveFailureCount} consecutive terminal delivery failures."
                : reason
        );

        IsActive = false;
        DisabledReason = effectiveReason;

        RegisterDomainEvent(
            new WebhookSubscriptionAutoDisabledDomainEvent(
                Id,
                TargetUrl,
                ConsecutiveFailureCount,
                effectiveReason
            )
        );

        return true;
    }

    /// <summary>
    ///     Rotates the signing secret, retaining the previous secret for the specified grace period.
    /// </summary>
    /// <param name="newSigningSecret">The newly generated signing secret.</param>
    /// <param name="gracePeriod">How long the previous secret remains valid alongside the new secret.</param>
    /// <param name="utcNow">The current UTC timestamp.</param>
    /// <returns>The current <see cref="WebhookSubscription" /> instance.</returns>
    public WebhookSubscription RotateSecret(
        string newSigningSecret,
        TimeSpan gracePeriod,
        DateTime utcNow
    )
    {
        var validatedSecret = ValidateRequired(newSigningSecret, nameof(newSigningSecret));

        if (gracePeriod > TimeSpan.Zero)
        {
            PreviousSigningSecret = SigningSecret;
            PreviousSecretExpiresAt = utcNow.Add(gracePeriod);
        }
        else
        {
            PreviousSigningSecret = null;
            PreviousSecretExpiresAt = null;
        }

        SigningSecret = validatedSecret;
        return this;
    }

    /// <summary>
    ///     Returns all currently valid signing secrets for payload signing at the specified timestamp.
    /// </summary>
    /// <param name="utcNow">The current UTC timestamp used to evaluate grace-period expiration.</param>
    /// <returns>A read-only list containing the primary secret and, if unexpired, the previous secret.</returns>
    public IReadOnlyList<string> GetActiveSigningSecrets(DateTime utcNow)
    {
        if (
            !string.IsNullOrWhiteSpace(PreviousSigningSecret)
            && PreviousSecretExpiresAt is not null
            && PreviousSecretExpiresAt > utcNow
        )
        {
            return [SigningSecret, PreviousSigningSecret];
        }

        return [SigningSecret];
    }

    /// <summary>
    ///     Determines whether this subscription is subscribed to the specified event type.
    /// </summary>
    /// <param name="eventType">The event type name to check.</param>
    /// <returns><see langword="true" /> if subscribed; otherwise, <see langword="false" />.</returns>
    public bool SubscribesTo(string eventType)
    {
        if (string.IsNullOrWhiteSpace(eventType))
        {
            return false;
        }

        var normalized = eventType.Trim().ToLowerInvariant();
        return _eventTypes.Contains(normalized);
    }

    private void SetEventTypes(IEnumerable<string> eventTypes)
    {
        ArgumentNullException.ThrowIfNull(eventTypes);

        var normalized = eventTypes
            .Where(e => !string.IsNullOrWhiteSpace(e))
            .Select(e => e.Trim().ToLowerInvariant())
            .Distinct(StringComparer.Ordinal)
            .ToList();

        if (normalized.Count == 0)
        {
            throw new WebHooksDomainException("At least one webhook event type is required.");
        }

        var unsupportedEventType = normalized.FirstOrDefault(e =>
            !WebhookEventTypes.IsSupported(e)
        );
        if (unsupportedEventType is not null)
        {
            throw new WebHooksDomainException(
                $"Unsupported webhook event type '{unsupportedEventType}'."
            );
        }

        _eventTypes.Clear();
        _eventTypes.AddRange(normalized);
    }

    private static string ValidateRequired(string value, string paramName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new WebHooksDomainException($"{paramName} is required.");
        }

        return value.Trim();
    }

    private static string TruncateReason(string reason)
    {
        const int maxReasonLength = 1000;
        return reason.Length <= maxReasonLength ? reason : reason[..maxReasonLength];
    }
}
