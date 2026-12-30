using BookWorm.Chassis.EventBus.Idempotency;

namespace BookWorm.Notification.IntegrationEvents.EventHandlers;

public sealed class BookRestockedIntegrationEventHandler(
    ISender sender,
    IRenderer renderer,
    IIntegrationEventIdempotencyGuard? idempotencyGuard = null,
    ILogger<BookRestockedIntegrationEventHandler>? logger = null
)
{
    private const string EmailSubject = "BookWorm: A Book You're Watching Is Back in Stock";
    private const string TemplateName = "Catalog/BackInStockAlertEmail";

    [WolverineHandler]
    public async Task Handle(
        BookRestockedIntegrationEvent message,
        CancellationToken cancellationToken
    )
    {
        if (string.IsNullOrWhiteSpace(message.Email))
        {
            return;
        }

        await idempotencyGuard.ExecuteAsync(
            message.Id,
            nameof(BookRestockedIntegrationEventHandler),
            async ct =>
            {
                var alert = message.ToBackInStockAlert();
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
