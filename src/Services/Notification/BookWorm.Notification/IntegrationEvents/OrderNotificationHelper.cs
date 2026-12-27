namespace BookWorm.Notification.IntegrationEvents;

internal static class OrderNotificationHelper
{
    public static async Task SendAsync(
        ISender sender,
        IRenderer renderer,
        Order order,
        string? email,
        CancellationToken cancellationToken,
        ILogger? logger = null
    )
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            logger?.LogWarning(
                "Skipping order {OrderId} ({Status}) notification because recipient email is missing",
                order.Id,
                order.Status
            );
            return;
        }

        var htmlBody = await renderer.RenderAsync(order, "Orders/OrderEmail", cancellationToken);

        using var mailMessage = OrderMimeMessageBuilder
            .Initialize()
            .WithTo(order.FullName, email)
            .WithSubject(order)
            .WithBody(htmlBody)
            .Build();

        await sender.SendAsync(mailMessage, cancellationToken);
    }
}
