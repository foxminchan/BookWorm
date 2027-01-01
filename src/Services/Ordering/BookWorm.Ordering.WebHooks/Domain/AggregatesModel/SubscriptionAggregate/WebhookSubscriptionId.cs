using Vogen;

namespace BookWorm.Ordering.WebHooks.Domain.AggregatesModel.SubscriptionAggregate;

[ValueObject<Guid>(Conversions.SystemTextJson)]
public readonly partial struct WebhookSubscriptionId;
