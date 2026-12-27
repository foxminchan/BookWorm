using BookWorm.Chassis.EventBus.Idempotency;

namespace BookWorm.Notification.IntegrationEvents.EventHandlers;

public sealed class CancelOrderCommandHandler(
    ISender sender,
    IRenderer renderer,
    IIntegrationEventIdempotencyGuard? idempotencyGuard = null,
    ILogger<CancelOrderCommandHandler>? logger = null
)
{
    [WolverineHandler]
    public async Task Handle(CancelOrderCommand message, CancellationToken cancellationToken)
    {
        await idempotencyGuard.ExecuteAsync(
            message.Id,
            nameof(CancelOrderCommandHandler),
            ct =>
                OrderNotificationHelper.SendAsync(
                    sender,
                    renderer,
                    message.ToOrder(),
                    message.Email,
                    ct,
                    logger
                ),
            logger: logger,
            cancellationToken: cancellationToken
        );
    }
}
