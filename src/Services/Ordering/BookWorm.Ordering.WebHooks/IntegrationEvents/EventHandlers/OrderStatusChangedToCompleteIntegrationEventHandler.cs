using BookWorm.Contracts;
using Wolverine;
using Wolverine.Attributes;

namespace BookWorm.Ordering.WebHooks.IntegrationEvents.EventHandlers;

public sealed class OrderStatusChangedToCompleteIntegrationEventHandler(
    IWebhookSubscriptionRepository subscriptionRepository,
    IWebhookDeliveryRepository deliveryRepository
)
{
    [WolverineHandler]
    public async Task Handle(
        OrderStatusChangedToCompleteIntegrationEvent message,
        IMessageContext messageContext,
        CancellationToken cancellationToken
    )
    {
        var payload = new WebhookOrderPayload(
            message.Id,
            WebhookEventTypes.OrderCompleted,
            message.CreationDate,
            message.OrderId,
            message.BasketId,
            message.FullName,
            message.Email,
            message.TotalMoney,
            message.ItemsJson
        );

        await WebhookFanOutHelper.FanOutAsync(
            subscriptionRepository,
            deliveryRepository,
            messageContext,
            payload,
            cancellationToken
        );
    }
}
