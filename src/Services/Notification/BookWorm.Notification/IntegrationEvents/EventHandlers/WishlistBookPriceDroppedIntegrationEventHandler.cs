using BookWorm.Chassis.EventBus.Idempotency;

namespace BookWorm.Notification.IntegrationEvents.EventHandlers;

public sealed class WishlistBookPriceDroppedIntegrationEventHandler(
    ISender sender,
    IRenderer renderer,
    IIntegrationEventIdempotencyGuard? idempotencyGuard = null,
    ILogger<WishlistBookPriceDroppedIntegrationEventHandler>? logger = null
)
{
    private const string EmailSubject = "BookWorm: Price Drop on Your Wishlist";
    private const string TemplateName = "Baskets/PriceDropAlertEmail";

    [WolverineHandler]
    public async Task Handle(
        WishlistBookPriceDroppedIntegrationEvent message,
        CancellationToken cancellationToken
    )
    {
        if (string.IsNullOrWhiteSpace(message.Email))
        {
            return;
        }

        await idempotencyGuard.ExecuteAsync(
            message.Id,
            nameof(WishlistBookPriceDroppedIntegrationEventHandler),
            async ct =>
            {
                var alert = message.ToPriceDropAlert();
                var htmlBody = await renderer.RenderAsync(alert, TemplateName, ct);

                using var mailMessage = OrderMimeMessageBuilder
                    .Initialize()
                    .WithTo(alert.FullName, message.Email)
                    .WithSubject(EmailSubject)
                    .WithBody(htmlBody)
                    .Build();

                await sender.SendAsync(mailMessage, ct);
            },
            logger: logger,
            cancellationToken: cancellationToken
        );
    }
}
