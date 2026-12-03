using BookWorm.Contracts;
using BookWorm.Notification.Domain.Models;
using BookWorm.Notification.Infrastructure.Render;
using BookWorm.Notification.Infrastructure.Senders;
using BookWorm.Notification.IntegrationEvents.EventHandlers;
using MimeKit;

namespace BookWorm.Notification.ContractTests.Consumers;

[Category("PactConsumer")]
public sealed class CompleteOrderConsumerTests
{
    private const decimal TotalMoney = 150.99m;
    private const string FullName = "John Doe";
    private const string ValidEmail = "customer@example.com";
    private static readonly Guid _messageId = Guid.Parse("0194e8a0-0000-7000-8000-000000000003");
    private static readonly Guid _orderId = Guid.Parse("0194e8a0-0000-7000-8000-000000000004");
    private static readonly DateTime _creationDate = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
    private Mock<IRenderer> _rendererMock = null!;
    private Mock<ISender> _senderMock = null!;

    [Before(Test)]
    public void SetUp()
    {
        _senderMock = new();
        _rendererMock = new();

        _senderMock
            .Setup(x => x.SendAsync(It.IsAny<MimeMessage>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        _rendererMock
            .Setup(x =>
                x.RenderAsync(It.IsAny<Order>(), It.IsAny<string>(), It.IsAny<CancellationToken>())
            )
            .ReturnsAsync("Rendered order content");
    }

    [Test]
    public async Task GivenValidCompleteOrderCommand_WhenHandling_ThenShouldSendEmail()
    {
        // Arrange
        var command = new CompleteOrderCommand(_orderId, FullName, ValidEmail, TotalMoney)
        {
            Id = _messageId,
            CreationDate = _creationDate,
        };
        var handler = new CompleteOrderCommandHandler(_senderMock.Object, _rendererMock.Object);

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
    public async Task GivenCompleteOrderCommandWithNullContact_WhenHandling_ThenShouldNotSendEmail()
    {
        // Arrange
        var command = new CompleteOrderCommand(_orderId, null, null, TotalMoney)
        {
            Id = _messageId,
            CreationDate = _creationDate,
        };
        var handler = new CompleteOrderCommandHandler(_senderMock.Object, _rendererMock.Object);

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
