using BookWorm.Chassis.EventBus.Idempotency;
using BookWorm.Contracts;
using BookWorm.Notification.Infrastructure.Render;
using BookWorm.Notification.Infrastructure.Senders;
using BookWorm.Notification.IntegrationEvents.EventHandlers;
using MimeKit;

namespace BookWorm.Notification.UnitTests.Handlers;

internal sealed class WishlistBookPriceDroppedIntegrationEventHandlerTests
{
    [Test]
    [AutoMoqDataSource]
    internal async Task GivenValidEmail_WhenHandling_ThenShouldRenderAndSendEmail(
        [Frozen] Mock<IRenderer> rendererMock,
        [Frozen] Mock<ISender> senderMock,
        Guid bookId
    )
    {
        var @event = new WishlistBookPriceDroppedIntegrationEvent(
            bookId,
            "Clean Architecture",
            40.00m,
            29.99m,
            "Alice Smith",
            "alice@example.com"
        );
        var handler = new WishlistBookPriceDroppedIntegrationEventHandler(
            senderMock.Object,
            rendererMock.Object
        );

        rendererMock
            .Setup(x =>
                x.RenderAsync(
                    It.IsAny<object>(),
                    "Baskets/PriceDropAlertEmail",
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync("<html>price drop</html>");

        await handler.Handle(@event, CancellationToken.None);

        rendererMock.Verify(
            x =>
                x.RenderAsync(
                    It.IsAny<object>(),
                    "Baskets/PriceDropAlertEmail",
                    It.IsAny<CancellationToken>()
                ),
            Times.Once
        );
        senderMock.Verify(
            x => x.SendAsync(It.IsAny<MimeMessage>(), It.IsAny<CancellationToken>()),
            Times.Once
        );
    }

    [Test]
    [AutoMoqArguments((object?)null)]
    [AutoMoqArguments("")]
    [AutoMoqArguments("   ")]
    internal async Task GivenNullOrEmptyEmail_WhenHandling_ThenShouldReturnWithoutSending(
        string? email,
        [Frozen] Mock<IRenderer> rendererMock,
        [Frozen] Mock<ISender> senderMock,
        Guid bookId
    )
    {
        var @event = new WishlistBookPriceDroppedIntegrationEvent(
            bookId,
            "Clean Architecture",
            40.00m,
            29.99m,
            "Alice Smith",
            email
        );
        var handler = new WishlistBookPriceDroppedIntegrationEventHandler(
            senderMock.Object,
            rendererMock.Object
        );

        await handler.Handle(@event, CancellationToken.None);

        rendererMock.Verify(
            x =>
                x.RenderAsync(
                    It.IsAny<object>(),
                    It.IsAny<string>(),
                    It.IsAny<CancellationToken>()
                ),
            Times.Never
        );
        senderMock.Verify(
            x => x.SendAsync(It.IsAny<MimeMessage>(), It.IsAny<CancellationToken>()),
            Times.Never
        );
    }

    [Test]
    [AutoMoqDataSource]
    internal async Task GivenDuplicateEvent_WhenHandling_ThenShouldIgnoreWithoutSendingEmail(
        [Frozen] Mock<IRenderer> rendererMock,
        [Frozen] Mock<ISender> senderMock,
        [Frozen] Mock<IIntegrationEventIdempotencyGuard> guardMock,
        WishlistBookPriceDroppedIntegrationEventHandler handler,
        Guid bookId
    )
    {
        var @event = new WishlistBookPriceDroppedIntegrationEvent(
            bookId,
            "Clean Architecture",
            40.00m,
            29.99m,
            "Alice Smith",
            "alice@example.com"
        );

        guardMock
            .Setup(x =>
                x.TryAcquireAsync(
                    @event.Id,
                    nameof(WishlistBookPriceDroppedIntegrationEventHandler),
                    null,
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(false);

        await handler.Handle(@event, CancellationToken.None);

        rendererMock.Verify(
            x =>
                x.RenderAsync(
                    It.IsAny<object>(),
                    It.IsAny<string>(),
                    It.IsAny<CancellationToken>()
                ),
            Times.Never
        );
        senderMock.Verify(
            x => x.SendAsync(It.IsAny<MimeMessage>(), It.IsAny<CancellationToken>()),
            Times.Never
        );
    }
}
