using BookWorm.Chassis.EventBus.Idempotency;
using BookWorm.Contracts;
using Wolverine;
using Wolverine.Attributes;

namespace BookWorm.Basket.IntegrationEvents.EventHandlers;

public sealed class BookPriceChangedIntegrationEventHandler(
    IWishlistRepository repository,
    IMessageBus bus,
    ILogger<BookPriceChangedIntegrationEventHandler> logger,
    IIntegrationEventIdempotencyGuard? idempotencyGuard = null
)
{
    [WolverineHandler]
    public async Task Handle(
        BookPriceChangedIntegrationEvent message,
        CancellationToken cancellationToken
    )
    {
        if (message.NewPrice >= message.PreviousPrice)
        {
            return;
        }

        await idempotencyGuard.ExecuteAsync(
            message.Id,
            nameof(BookPriceChangedIntegrationEventHandler),
            async ct =>
            {
                var wishlists = await repository.GetWishlistsByBookIdAsync(
                    message.BookId.ToString(),
                    ct
                );

                foreach (var wishlist in wishlists)
                {
                    ct.ThrowIfCancellationRequested();

                    if (string.IsNullOrWhiteSpace(wishlist.Email))
                    {
                        logger.LogDebug(
                            "Skipping price-drop alert for wishlist {WishlistId} because no customer email was captured",
                            (string)wishlist.Id
                        );
                        continue;
                    }

                    await bus.PublishAsync(
                        new WishlistBookPriceDroppedIntegrationEvent(
                            message.BookId,
                            message.BookName,
                            message.PreviousPrice,
                            message.NewPrice,
                            wishlist.FullName,
                            wishlist.Email
                        )
                    );
                }
            },
            logger: logger,
            cancellationToken: cancellationToken
        );
    }
}
