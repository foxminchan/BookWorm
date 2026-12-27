using BookWorm.Chassis.EventBus.Idempotency;

namespace BookWorm.Notification.IntegrationEvents.EventHandlers;

public sealed class CompleteOrderCommandHandler(
    ISender sender,
    IRenderer renderer,
    IIntegrationEventIdempotencyGuard? idempotencyGuard = null,
    ILogger<CompleteOrderCommandHandler>? logger = null
)
{
    [WolverineHandler]
    public async Task Handle(CompleteOrderCommand message, CancellationToken cancellationToken)
    {
        await idempotencyGuard.ExecuteAsync(
            message.Id,
            nameof(CompleteOrderCommandHandler),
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
