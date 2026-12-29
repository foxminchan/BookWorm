using BookWorm.Ordering.WebHooks.Infrastructure.Delivery;
using BookWorm.Ordering.WebHooks.Infrastructure.Delivery.Dispatcher;
using Wolverine;
using Wolverine.Attributes;

namespace BookWorm.Ordering.WebHooks.IntegrationEvents.EventHandlers;

public sealed class DeliverWebhookCommandHandler(
    IWebhookDeliveryRepository deliveryRepository,
    IWebhookSubscriptionRepository subscriptionRepository,
    IWebhookDispatcher dispatcher,
    TimeProvider timeProvider,
    ILogger<DeliverWebhookCommandHandler>? logger = null
)
{
    private const int MaxAttempts = 4;

    [WolverineHandler]
    public async Task Handle(
        DeliverWebhookCommand command,
        IMessageContext? messageContext = null,
        CancellationToken cancellationToken = default
    )
    {
        var delivery = await deliveryRepository.GetByIdForUpdateAsync(
            command.DeliveryId,
            cancellationToken
        );

        if (delivery is null || delivery.Status == WebhookDeliveryStatus.Succeeded)
        {
            return;
        }

        var subscription = await subscriptionRepository.GetByIdAsync(
            (Guid)delivery.SubscriptionId,
            cancellationToken
        );

        if (subscription is null || !subscription.IsActive)
        {
            delivery.MarkDeadLettered(null, "Webhook subscription is missing or inactive.");
            await deliveryRepository.UnitOfWork.SaveEntitiesAsync(cancellationToken);
            return;
        }

        var result = await dispatcher.DispatchAsync(subscription, delivery, cancellationToken);

        if (result.Succeeded)
        {
            delivery.MarkSucceeded(
                result.StatusCode ?? StatusCodes.Status200OK,
                timeProvider.GetUtcNow().UtcDateTime
            );
            await deliveryRepository.UnitOfWork.SaveEntitiesAsync(cancellationToken);
            return;
        }

        var attempts = messageContext?.Envelope?.Attempts ?? 1;
        if (attempts >= MaxAttempts)
        {
            delivery.MarkDeadLettered(result.StatusCode, result.Error);
        }
        else
        {
            delivery.MarkAttemptFailed(result.StatusCode, result.Error);
        }

        await deliveryRepository.UnitOfWork.SaveEntitiesAsync(cancellationToken);

        logger?.LogWarning(
            "Webhook delivery {DeliveryId} to {TargetUrl} failed on attempt {Attempt}: {Error}",
            delivery.Id,
            subscription.TargetUrl,
            attempts,
            result.Error
        );

        throw new WebhookDeliveryException(
            result.Error ?? "Webhook delivery failed.",
            result.StatusCode
        );
    }
}
