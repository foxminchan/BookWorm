using BookWorm.Ordering.WebHooks.Configurations;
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
    ILogger<DeliverWebhookCommandHandler>? logger = null,
    IOptionsMonitor<WebHooksOptions>? optionsMonitor = null
)
{
    private const int MaxAttempts = 4;
    private const int DefaultAutoDisableFailureThreshold = 10;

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
            subscription.RecordDeliverySuccess();
            await deliveryRepository.UnitOfWork.SaveEntitiesAsync(cancellationToken);
            return;
        }

        var attempts = messageContext?.Envelope?.Attempts ?? 1;
        var autoDisabled = false;
        if (!result.IsRetryable || attempts >= MaxAttempts)
        {
            delivery.MarkDeadLettered(result.StatusCode, result.Error);
            var threshold = optionsMonitor?.CurrentValue.AutoDisableFailureThreshold
                ?? DefaultAutoDisableFailureThreshold;
            var reason = result.Error
                ?? $"Automatically disabled after {threshold} consecutive terminal delivery failures.";
            autoDisabled = subscription.RecordTerminalDeliveryFailure(threshold, reason);
        }
        else
        {
            delivery.MarkAttemptFailed(result.StatusCode, result.Error);
        }

        await deliveryRepository.UnitOfWork.SaveEntitiesAsync(cancellationToken);

        if (autoDisabled)
        {
            logger?.LogError(
                "Webhook subscription {SubscriptionId} ({TargetUrl}) was automatically disabled after {ConsecutiveFailureCount} consecutive terminal delivery failures. Reason: {DisabledReason}",
                subscription.Id,
                subscription.TargetUrl,
                subscription.ConsecutiveFailureCount,
                subscription.DisabledReason
            );
        }

        logger?.LogWarning(
            "Webhook delivery {DeliveryId} to {TargetUrl} failed on attempt {Attempt} (retryable: {IsRetryable}): {Error}",
            delivery.Id,
            subscription.TargetUrl,
            attempts,
            result.IsRetryable,
            result.Error
        );

        throw new WebhookDeliveryException(
            result.Error ?? "Webhook delivery failed.",
            result.StatusCode,
            result.IsRetryable
        );
    }
}
