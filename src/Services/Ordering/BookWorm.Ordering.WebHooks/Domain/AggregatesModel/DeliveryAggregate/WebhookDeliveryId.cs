using Vogen;

namespace BookWorm.Ordering.WebHooks.Domain.AggregatesModel.DeliveryAggregate;

[ValueObject<Guid>(Conversions.SystemTextJson)]
public readonly partial struct WebhookDeliveryId;
