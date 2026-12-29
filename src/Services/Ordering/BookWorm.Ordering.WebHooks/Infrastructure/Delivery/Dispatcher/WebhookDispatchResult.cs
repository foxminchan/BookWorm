namespace BookWorm.Ordering.WebHooks.Infrastructure.Delivery.Dispatcher;

public sealed record WebhookDispatchResult(
    bool Succeeded,
    int? StatusCode = null,
    string? Error = null
);
