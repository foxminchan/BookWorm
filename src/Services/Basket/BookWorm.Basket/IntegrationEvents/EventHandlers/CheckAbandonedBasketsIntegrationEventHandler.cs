using BookWorm.Basket.Configurations;
using BookWorm.Chassis.EventBus.Idempotency;
using BookWorm.Contracts;
using Microsoft.Extensions.Options;
using Wolverine;
using Wolverine.Attributes;

namespace BookWorm.Basket.IntegrationEvents.EventHandlers;

public sealed class CheckAbandonedBasketsIntegrationEventHandler(
    IBasketRepository repository,
    IMessageBus bus,
    ILogger<CheckAbandonedBasketsIntegrationEventHandler> logger,
    IOptions<AbandonedBasketOptions>? options = null,
    IIntegrationEventIdempotencyGuard? idempotencyGuard = null
)
{
    private static readonly TimeSpan _defaultThreshold = TimeSpan.FromHours(24);

    [WolverineHandler]
    public async Task Handle(
        CheckAbandonedBasketsIntegrationEvent message,
        CancellationToken cancellationToken
    )
    {
        await idempotencyGuard.ExecuteAsync(
            message.Id,
            nameof(CheckAbandonedBasketsIntegrationEventHandler),
            async ct =>
            {
                var threshold = options?.Value.AbandonmentThreshold ?? _defaultThreshold;
                var abandonedBaskets = await repository.GetAbandonedBasketsAsync(threshold, ct);

                foreach (var basket in abandonedBaskets)
                {
                    ct.ThrowIfCancellationRequested();

                    var basketId = (string)basket.Id;

                    if (string.IsNullOrWhiteSpace(basket.Email))
                    {
                        logger.LogDebug(
                            "Skipping abandoned basket {BasketId} because no customer email was captured",
                            basketId
                        );
                        continue;
                    }

                    if (!Guid.TryParse(basketId, out var basketGuid))
                    {
                        logger.LogWarning(
                            "Skipping abandoned basket {BasketId} because its ID is not a valid GUID",
                            basketId
                        );
                        continue;
                    }

                    var totalQuantity = basket.Items.Sum(i => i.Quantity);
                    var lastActivity = basket.LastActivityAtUtc ?? DateTime.UtcNow;

                    // Mark reminder sent before publishing so a Redis failure or concurrent worker
                    // cannot emit duplicate reminder emails.
                    await repository.MarkReminderSentAsync(basketId, DateTime.UtcNow, ct);

                    await bus.PublishAsync(
                        new BasketAbandonedIntegrationEvent(
                            basketGuid,
                            basket.FullName,
                            basket.Email,
                            basket.Items.Count,
                            totalQuantity,
                            lastActivity
                        )
                    );
                }
            },
            logger: logger,
            cancellationToken: cancellationToken
        );
    }
}
