using BookWorm.Chassis.EventBus.Idempotency;

namespace BookWorm.Notification.IntegrationEvents.EventHandlers;

public sealed class PlaceOrderCommandHandler(
    ISender sender,
    IRenderer renderer,
    IIntegrationEventIdempotencyGuard? idempotencyGuard = null,
    ILogger<PlaceOrderCommandHandler>? logger = null
)
{
    [WolverineHandler]
    public async Task Handle(PlaceOrderCommand message, CancellationToken cancellationToken)
    {
        await idempotencyGuard.ExecuteAsync(
            message.OrderId,
            nameof(PlaceOrderCommandHandler),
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
