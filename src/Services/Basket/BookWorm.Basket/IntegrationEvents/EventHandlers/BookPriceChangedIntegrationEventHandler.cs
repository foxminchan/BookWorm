using BookWorm.Contracts;
using Wolverine;
using Wolverine.Attributes;

namespace BookWorm.Basket.IntegrationEvents.EventHandlers;

public sealed class BookPriceChangedIntegrationEventHandler(
    IWishlistRepository repository,
    IMessageBus bus,
    ILogger<BookPriceChangedIntegrationEventHandler> logger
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

        var wishlists = await repository.GetWishlistsByBookIdAsync(
            message.BookId.ToString(),
            cancellationToken
        );

        foreach (var wishlist in wishlists)
        {
            cancellationToken.ThrowIfCancellationRequested();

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
    }
}
