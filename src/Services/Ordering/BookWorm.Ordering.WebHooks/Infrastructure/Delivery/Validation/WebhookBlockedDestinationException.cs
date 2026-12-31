namespace BookWorm.Ordering.WebHooks.Infrastructure.Delivery.Validation;

public sealed class WebhookBlockedDestinationException(string message) : Exception(message);
