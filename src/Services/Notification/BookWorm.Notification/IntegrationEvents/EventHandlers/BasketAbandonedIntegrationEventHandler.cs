using BookWorm.Chassis.EventBus.Idempotency;

namespace BookWorm.Notification.IntegrationEvents.EventHandlers;

public sealed class BasketAbandonedIntegrationEventHandler(
    ISender sender,
    IRenderer renderer,
    IIntegrationEventIdempotencyGuard? idempotencyGuard = null,
    ILogger<BasketAbandonedIntegrationEventHandler>? logger = null
)
{
    private const string EmailSubject = "BookWorm: You Left Items in Your Basket";
    private const string TemplateName = "Baskets/AbandonedBasketEmail";

    [WolverineHandler]
    public async Task Handle(
        BasketAbandonedIntegrationEvent message,
        CancellationToken cancellationToken
    )
    {
        if (string.IsNullOrWhiteSpace(message.Email))
        {
            return;
        }

        await idempotencyGuard.ExecuteAsync(
            message.Id,
            nameof(BasketAbandonedIntegrationEventHandler),
            async ct =>
            {
                var reminder = message.ToAbandonedBasketReminder();
                var htmlBody = await renderer.RenderAsync(reminder, TemplateName, ct);

                using var mailMessage = OrderMimeMessageBuilder
                    .Initialize()
                    .WithTo(reminder.FullName, message.Email)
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
