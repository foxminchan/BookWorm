using BookWorm.Contracts;
using BookWorm.Ordering.Domain.AggregatesModel.OrderAggregate;
using BookWorm.Ordering.IntegrationEvents.EventHandlers;

namespace BookWorm.Ordering.ContractTests.Consumers;

[Category("PactConsumer")]
public sealed class DeleteBasketFailedConsumerTests
{
    private const string Email = "test@example.com";
    private const decimal TotalMoney = 100.00m;
    private static readonly Guid _messageId = Guid.Parse("0194e8a0-0000-7000-8000-000000000022");
    private static readonly Guid _basketId = Guid.Parse("0194e8a0-0000-7000-8000-000000000023");
    private static readonly Guid _orderId = Guid.Parse("0194e8a0-0000-7000-8000-000000000024");
    private static readonly DateTime _creationDate = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
    private Mock<IOrderRepository> _repositoryMock = null!;

    [Before(Test)]
    public void SetUp()
    {
        _repositoryMock = new();
    }

    [Test]
    public async Task GivenDeleteBasketFailedCommand_WhenPublished_ThenConsumerShouldConsumeItAndDeleteOrder()
    {
        // Arrange
        _repositoryMock
            .Setup(x => x.SoftDeleteAsync(_orderId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var command = new DeleteBasketFailedCommand(_basketId, Email, _orderId, TotalMoney)
        {
            Id = _messageId,
            CreationDate = _creationDate,
        };
        var handler = new DeleteBasketFailedCommandHandler(_repositoryMock.Object);

        // Act
        await PactTests.Helper.VerifyConsumerMessageAsync(
            "Ordering",
            "Finance",
            command,
            async pactCommand => await handler.Handle(pactCommand, CancellationToken.None)
        );
        _repositoryMock.Verify(
            x => x.SoftDeleteAsync(_orderId, It.IsAny<CancellationToken>()),
            Times.Once
        );
    }

    [Test]
    public async Task GivenDeleteBasketFailedCommandWithNullEmail_WhenPublished_ThenConsumerShouldConsumeItAndDeleteOrder()
    {
        // Arrange
        _repositoryMock
            .Setup(x => x.SoftDeleteAsync(_orderId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var command = new DeleteBasketFailedCommand(_basketId, null, _orderId, TotalMoney)
        {
            Id = _messageId,
            CreationDate = _creationDate,
        };
        var handler = new DeleteBasketFailedCommandHandler(_repositoryMock.Object);

        // Act
        await PactTests.Helper.VerifyConsumerMessageAsync(
            "Ordering",
            "Finance",
            command,
            async pactCommand => await handler.Handle(pactCommand, CancellationToken.None),
            "customer email is null",
            "nullable email"
        );
        _repositoryMock.Verify(
            x => x.SoftDeleteAsync(_orderId, It.IsAny<CancellationToken>()),
            Times.Once
        );
    }
}
