using BookWorm.Contracts;
using BookWorm.Ordering.IntegrationEvents.EventHandlers;
using Microsoft.Extensions.Logging;

namespace BookWorm.Ordering.ContractTests.Consumers;

[Category("PactConsumer")]
public sealed class DeleteBasketCompleteConsumerTests
{
    private const decimal TotalMoney = 125.99m;
    private static readonly Guid _messageId = Guid.Parse("0194e8a0-0000-7000-8000-000000000020");
    private static readonly Guid _orderId = Guid.Parse("0194e8a0-0000-7000-8000-000000000021");
    private static readonly DateTime _creationDate = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
    private Mock<ILogger<DeleteBasketCompleteCommandHandler>> _loggerMock = null!;

    [Before(Test)]
    public void SetUp()
    {
        _loggerMock = new();
        _loggerMock.Setup(x => x.IsEnabled(LogLevel.Information)).Returns(true);
    }

    [Test]
    public async Task GivenDeleteBasketCompleteCommand_WhenPublished_ThenConsumerShouldConsumeItAndLogInformation()
    {
        // Arrange
        var command = new DeleteBasketCompleteCommand(_orderId, TotalMoney)
        {
            Id = _messageId,
            CreationDate = _creationDate,
        };
        var handler = new DeleteBasketCompleteCommandHandler(_loggerMock.Object);

        // Act
        await PactTests.Helper.VerifyConsumerMessageAsync(
            "Ordering",
            "Finance",
            command,
            async pactCommand => await handler.Handle(pactCommand, CancellationToken.None)
        );

        // Assert
        _loggerMock.Verify(
            x =>
                x.Log(
                    LogLevel.Information,
                    It.IsAny<EventId>(),
                    It.IsAny<It.IsAnyType>(),
                    It.IsAny<Exception?>(),
                    It.IsAny<Func<It.IsAnyType, Exception?, string>>()
                ),
            Times.Once
        );
    }
}
