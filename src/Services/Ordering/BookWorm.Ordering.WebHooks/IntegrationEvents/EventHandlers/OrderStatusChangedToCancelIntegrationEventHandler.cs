using BookWorm.Contracts;
using Wolverine;
using Wolverine.Attributes;

namespace BookWorm.Ordering.WebHooks.IntegrationEvents.EventHandlers;

public sealed class OrderStatusChangedToCancelIntegrationEventHandler(
    IWebhookSubscriptionRepository subscriptionRepository,
    IWebhookDeliveryRepository deliveryRepository
)
{
    [WolverineHandler]
    public async Task Handle(
        OrderStatusChangedToCancelIntegrationEvent message,
        IMessageContext messageContext,
        CancellationToken cancellationToken
    )
    {
        var payload = new WebhookOrderPayload(
            message.Id,
            WebhookEventTypes.OrderCancelled,
            message.CreationDate,
            message.OrderId,
            message.BasketId,
            message.FullName,
            message.Email,
            message.TotalMoney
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
