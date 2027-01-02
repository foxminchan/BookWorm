using BookWorm.Chassis.EventBus.Idempotency;
using BookWorm.Contracts;
using BookWorm.Notification.Infrastructure.Render;
using BookWorm.Notification.Infrastructure.Senders;
using BookWorm.Notification.IntegrationEvents.EventHandlers;
using MimeKit;

namespace BookWorm.Notification.UnitTests.Handlers;

internal sealed class CancelOrderCommandHandlerTests
{
    [Test]
    [AutoMoqDataSource]
    internal async Task GivenValidEmail_WhenHandling_ThenShouldRenderAndSendEmail(
        [Frozen] Mock<IRenderer> rendererMock,
        [Frozen] Mock<ISender> senderMock,
        Guid orderId
    )
    {
        var command = new CancelOrderCommand(orderId, "John Doe", "john@example.com", 99.99m);
        var handler = new CancelOrderCommandHandler(senderMock.Object, rendererMock.Object);

        rendererMock
            .Setup(x =>
                x.RenderAsync(
                    It.IsAny<object>(),
                    "Orders/OrderEmail",
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync("<html>rendered</html>");

        await handler.Handle(command, CancellationToken.None);

        rendererMock.Verify(
            x =>
                x.RenderAsync(
                    It.IsAny<object>(),
                    "Orders/OrderEmail",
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
        Guid orderId
    )
    {
        var command = new CancelOrderCommand(orderId, "John Doe", email, 99.99m);
        var handler = new CancelOrderCommandHandler(senderMock.Object, rendererMock.Object);

        await handler.Handle(command, CancellationToken.None);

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
    internal async Task GivenDuplicateCommand_WhenHandling_ThenShouldIgnoreWithoutSendingEmail(
        [Frozen] Mock<IRenderer> rendererMock,
        [Frozen] Mock<ISender> senderMock,
        [Frozen] Mock<IIntegrationEventIdempotencyGuard> guardMock,
        CancelOrderCommandHandler handler,
        Guid orderId
    )
    {
        var command = new CancelOrderCommand(orderId, "John Doe", "john@example.com", 99.99m);

        guardMock
            .Setup(x =>
                x.TryAcquireAsync(
                    command.Id,
                    nameof(CancelOrderCommandHandler),
                    null,
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(false);

        await handler.Handle(command, CancellationToken.None);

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
