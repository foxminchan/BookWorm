using BookWorm.Basket.Domain.AggregatesModel.BasketAggregate;
using BookWorm.Basket.IntegrationEvents.EventHandlers;
using BookWorm.Contracts;

namespace BookWorm.Basket.ContractTests.Consumers;

[Category("PactConsumer")]
public sealed class PlaceOrderConsumerTests
{
    private const string Email = "test@example.com";
    private const decimal TotalMoney = 99.99m;
    private static readonly Guid _messageId = Guid.Parse("0194e8a0-0000-7000-8000-000000000030");
    private static readonly Guid _basketId = Guid.Parse("0194e8a0-0000-7000-8000-000000000031");
    private static readonly Guid _orderId = Guid.Parse("0194e8a0-0000-7000-8000-000000000032");
    private static readonly DateTime _creationDate = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
    private Mock<IBasketRepository> _repositoryMock = null!;

    [Before(Test)]
    public void SetUp()
    {
        _repositoryMock = new();
    }

    [Test]
    public async Task GivenValidPlaceOrderCommand_WhenHandling_ThenShouldDeleteBasket()
    {
        // Arrange
        _repositoryMock
            .Setup(x => x.DeleteBasketAsync(_basketId.ToString(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var command = new PlaceOrderCommand(_basketId, "Test User", Email, _orderId, TotalMoney)
        {
            Id = _messageId,
            CreationDate = _creationDate,
        };
        var handler = new PlaceOrderCommandHandler(_repositoryMock.Object);

        // Act
        await PactTests.Helper.VerifyConsumerMessageAsync(
            "Basket",
            "Finance",
            command,
            async pactCommand => await handler.Handle(pactCommand, CancellationToken.None)
        );

        // Assert
        _repositoryMock.Verify(
            x => x.DeleteBasketAsync(_basketId.ToString(), It.IsAny<CancellationToken>()),
            Times.Once
        );
    }
}
