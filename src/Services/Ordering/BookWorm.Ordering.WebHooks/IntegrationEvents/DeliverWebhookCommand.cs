namespace BookWorm.Ordering.WebHooks.IntegrationEvents;

public sealed record DeliverWebhookCommand(Guid DeliveryId);
