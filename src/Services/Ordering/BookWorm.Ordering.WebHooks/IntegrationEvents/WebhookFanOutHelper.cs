using System.Text.Json;
using BookWorm.Ordering.WebHooks.Domain.AggregatesModel.SubscriptionAggregate.Specifications;
using Wolverine;

namespace BookWorm.Ordering.WebHooks.IntegrationEvents;

internal static class WebhookFanOutHelper
{
    private static readonly JsonSerializerOptions _jsonOptions = new(JsonSerializerDefaults.Web);

    public static async Task FanOutAsync(
        IWebhookSubscriptionRepository subscriptionRepository,
        IWebhookDeliveryRepository deliveryRepository,
        IMessageContext messageContext,
        WebhookOrderPayload payload,
        CancellationToken cancellationToken = default
    )
    {
        var subscriptions = await subscriptionRepository.ListAsync(
            new ActiveSubscriptionsByEventTypeSpec(payload.EventType),
            cancellationToken
        );

        if (subscriptions.Count == 0)
        {
            return;
        }

        var eventId = payload.EventId.ToString("N");
        var serializedPayload = JsonSerializer.Serialize(payload, _jsonOptions);
        var createdDeliveries = new List<WebhookDelivery>(subscriptions.Count);

        foreach (var subscriptionId in subscriptions.Select(subscription => subscription.Id))
        {
            if (await deliveryRepository.ExistsAsync(subscriptionId, eventId, cancellationToken))
            {
                continue;
            }

            var delivery = new WebhookDelivery(
                subscriptionId,
                eventId,
                payload.EventType,
                serializedPayload
            );

            await deliveryRepository.AddAsync(delivery, cancellationToken);
            createdDeliveries.Add(delivery);
        }

        if (createdDeliveries.Count == 0)
        {
            return;
        }

        await deliveryRepository.UnitOfWork.SaveEntitiesAsync(cancellationToken);

        foreach (var delivery in createdDeliveries)
        {
            await messageContext.PublishAsync(new DeliverWebhookCommand((Guid)delivery.Id));
        }
    }
}
