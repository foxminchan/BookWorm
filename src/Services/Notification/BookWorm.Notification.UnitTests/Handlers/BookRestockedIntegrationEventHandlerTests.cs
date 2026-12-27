using BookWorm.Chassis.EventBus.Idempotency;
using BookWorm.Contracts;
using BookWorm.Notification.Infrastructure.Render;
using BookWorm.Notification.Infrastructure.Senders;
using BookWorm.Notification.IntegrationEvents.EventHandlers;
using MimeKit;

namespace BookWorm.Notification.UnitTests.Handlers;

public sealed class BookRestockedIntegrationEventHandlerTests
{
    private readonly BookRestockedIntegrationEventHandler _handler;
    private readonly Mock<IRenderer> _rendererMock = new();
    private readonly Mock<ISender> _senderMock = new();

    public BookRestockedIntegrationEventHandlerTests()
    {
        _handler = new(_senderMock.Object, _rendererMock.Object);
    }

    [Test]
    public async Task GivenValidEmail_WhenHandling_ThenShouldRenderAndSendEmail()
    {
        var @event = new BookRestockedIntegrationEvent(
            Guid.CreateVersion7(),
            "Clean Architecture",
            10,
            "Alice Smith",
            "alice@example.com"
        );

        _rendererMock
            .Setup(x =>
                x.RenderAsync(
                    It.IsAny<object>(),
                    "Catalog/BackInStockAlertEmail",
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync("<html>back in stock</html>");

        await _handler.Handle(@event, CancellationToken.None);

        _rendererMock.Verify(
            x =>
                x.RenderAsync(
                    It.IsAny<object>(),
                    "Catalog/BackInStockAlertEmail",
                    It.IsAny<CancellationToken>()
                ),
            Times.Once
        );
        _senderMock.Verify(
            x => x.SendAsync(It.IsAny<MimeMessage>(), It.IsAny<CancellationToken>()),
            Times.Once
        );
    }

    [Test]
    [Arguments(null)]
    [Arguments("")]
    [Arguments("   ")]
    public async Task GivenNullOrEmptyEmail_WhenHandling_ThenShouldReturnWithoutSending(
        string? email
    )
    {
        var @event = new BookRestockedIntegrationEvent(
            Guid.CreateVersion7(),
            "Clean Architecture",
            10,
            "Alice Smith",
            email
        );

        await _handler.Handle(@event, CancellationToken.None);

        _rendererMock.Verify(
            x =>
                x.RenderAsync(
                    It.IsAny<object>(),
                    It.IsAny<string>(),
                    It.IsAny<CancellationToken>()
                ),
            Times.Never
        );
        _senderMock.Verify(
            x => x.SendAsync(It.IsAny<MimeMessage>(), It.IsAny<CancellationToken>()),
            Times.Never
        );
    }

    [Test]
    public async Task GivenDuplicateEvent_WhenHandling_ThenShouldIgnoreWithoutSendingEmail()
    {
        var @event = new BookRestockedIntegrationEvent(
            Guid.CreateVersion7(),
            "Clean Architecture",
            10,
            "Alice Smith",
            "alice@example.com"
        );

        var guardMock = new Mock<IIntegrationEventIdempotencyGuard>();
        guardMock
            .Setup(x =>
                x.TryAcquireAsync(
                    @event.Id,
                    nameof(BookRestockedIntegrationEventHandler),
                    null,
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(false);

        var handler = new BookRestockedIntegrationEventHandler(
            _senderMock.Object,
            _rendererMock.Object,
            guardMock.Object
        );

        await handler.Handle(@event, CancellationToken.None);

        _rendererMock.Verify(
            x =>
                x.RenderAsync(
                    It.IsAny<object>(),
                    It.IsAny<string>(),
                    It.IsAny<CancellationToken>()
                ),
            Times.Never
        );
        _senderMock.Verify(
            x => x.SendAsync(It.IsAny<MimeMessage>(), It.IsAny<CancellationToken>()),
            Times.Never
        );
    }
}
