using BookWorm.Contracts;
using BookWorm.Notification.Domain.Models;
using BookWorm.Notification.Infrastructure.Render;
using BookWorm.Notification.Infrastructure.Senders;
using BookWorm.Notification.IntegrationEvents.EventHandlers;
using MimeKit;

namespace BookWorm.Notification.ContractTests.Consumers;

[Category("PactConsumer")]
public sealed class PlaceOrderConsumerTests
{
    private static readonly Guid _messageId = Guid.Parse("0194e8a0-0000-7000-8000-000000000005");
    private static readonly Guid _basketId = Guid.Parse("0194e8a0-0000-7000-8000-000000000006");
    private static readonly Guid _orderId = Guid.Parse("0194e8a0-0000-7000-8000-000000000007");
    private static readonly DateTime _creationDate = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
    private Mock<IRenderer> _rendererMock = null!;
    private Mock<ISender> _senderMock = null!;

    [Before(Test)]
    public void SetUp()
    {
        _senderMock = new();
        _senderMock
            .Setup(x => x.SendAsync(It.IsAny<MimeMessage>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        _rendererMock = new();
        _rendererMock
            .Setup(x =>
                x.RenderAsync(It.IsAny<Order>(), It.IsAny<string>(), It.IsAny<CancellationToken>())
            )
            .ReturnsAsync("Rendered order content");
    }

    [Test]
    public async Task GivenValidPlaceOrderCommand_WhenHandling_ThenShouldSendEmail()
    {
        // Arrange
        var command = new PlaceOrderCommand(
            _basketId,
            "John Doe",
            "john.doe@example.com",
            _orderId,
            99.99m
        )
        {
            Id = _messageId,
            CreationDate = _creationDate,
        };
        var handler = new PlaceOrderCommandHandler(_senderMock.Object, _rendererMock.Object);

        // Act
        await PactTests.Helper.VerifyConsumerMessageAsync(
            "Notification",
            "Finance",
            command,
            async pactCommand => await handler.Handle(pactCommand, CancellationToken.None)
        );

        // Assert
        _senderMock.Verify(
            x => x.SendAsync(It.IsAny<MimeMessage>(), It.IsAny<CancellationToken>()),
            Times.Once
        );
    }

    [Test]
    public async Task GivenPlaceOrderCommandWithNullContact_WhenHandling_ThenShouldNotSendEmail()
    {
        // Arrange
        var command = new PlaceOrderCommand(_basketId, null, null, _orderId, 99.99m)
        {
            Id = _messageId,
            CreationDate = _creationDate,
        };
        var handler = new PlaceOrderCommandHandler(_senderMock.Object, _rendererMock.Object);

        // Act
        await PactTests.Helper.VerifyConsumerMessageAsync(
            "Notification",
            "Finance",
            command,
            async pactCommand => await handler.Handle(pactCommand, CancellationToken.None),
            "customer contact is null",
            "nullable contact"
        );

        // Assert
        _senderMock.Verify(
            x => x.SendAsync(It.IsAny<MimeMessage>(), It.IsAny<CancellationToken>()),
            Times.Never
        );
    }
}
