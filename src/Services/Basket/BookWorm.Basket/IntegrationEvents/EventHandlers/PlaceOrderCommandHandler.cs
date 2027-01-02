using BookWorm.Chassis.EventBus.Idempotency;
using BookWorm.Contracts;
using Wolverine.Attributes;

namespace BookWorm.Basket.IntegrationEvents.EventHandlers;

public sealed class PlaceOrderCommandHandler(
    IBasketRepository repository,
    IIntegrationEventIdempotencyGuard? idempotencyGuard = null,
    ILogger<PlaceOrderCommandHandler>? logger = null
)
{
    [WolverineHandler]
    public async Task<IIntegrationEvent> Handle(
        PlaceOrderCommand command,
        CancellationToken cancellationToken
    )
    {
        if (
            idempotencyGuard is not null
            && !await idempotencyGuard.TryAcquireAsync(
                command.OrderId,
                nameof(PlaceOrderCommandHandler),
                cancellationToken: cancellationToken
            )
        )
        {
            if (logger?.IsEnabled(LogLevel.Debug) == true)
            {
                logger.LogDebug(
                    "Skipping duplicate PlaceOrderCommand for order {OrderId}; returning completed event",
                    command.OrderId
                );
            }

            return new BasketDeletedCompleteIntegrationEvent(
                command.OrderId,
                command.BasketId,
                command.TotalMoney
            );
        }

        try
        {
            var basketDeleted = await repository.DeleteBasketAsync(
                command.BasketId.ToString(),
                cancellationToken
            );

            if (basketDeleted)
            {
                return new BasketDeletedCompleteIntegrationEvent(
                    command.OrderId,
                    command.BasketId,
                    command.TotalMoney
                );
            }

            logger?.LogWarning(
                "Failed to delete basket for order {OrderId}; emitting BasketDeletedFailedIntegrationEvent",
                command.OrderId
            );

            if (idempotencyGuard is null)
            {
                return new BasketDeletedFailedIntegrationEvent(
                    command.OrderId,
                    command.BasketId,
                    command.Email,
                    command.TotalMoney
                );
            }

            try
            {
                await idempotencyGuard.ReleaseAsync(
                    command.OrderId,
                    nameof(PlaceOrderCommandHandler),
                    CancellationToken.None
                );
            }
            catch (Exception releaseEx)
            {
                logger?.LogError(
                    releaseEx,
                    "Failed to release idempotency lock for order {OrderId} after missing basket",
                    command.OrderId
                );
            }

            return new BasketDeletedFailedIntegrationEvent(
                command.OrderId,
                command.BasketId,
                command.Email,
                command.TotalMoney
            );
        }
        catch
        {
            if (idempotencyGuard is null)
            {
                throw;
            }

            try
            {
                await idempotencyGuard.ReleaseAsync(
                    command.OrderId,
                    nameof(PlaceOrderCommandHandler),
                    CancellationToken.None
                );
            }
            catch (Exception releaseEx)
            {
                logger?.LogError(
                    releaseEx,
                    "Failed to release idempotency lock for order {OrderId} after PlaceOrderCommand failure",
                    command.OrderId
                );
            }

            throw;
        }
    }
}
