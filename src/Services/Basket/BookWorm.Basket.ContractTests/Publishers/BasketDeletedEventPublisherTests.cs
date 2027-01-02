using BookWorm.Basket.Domain.AggregatesModel.BasketAggregate;
using BookWorm.Basket.IntegrationEvents.EventHandlers;
using BookWorm.Contracts;
using BookWorm.Testing.Pact;

namespace BookWorm.Basket.ContractTests.Publishers;

[Category("PactProvider")]
public sealed class BasketDeletedEventPublisherTests
{
    private const string Email = "test@example.com";
    private const decimal TotalMoney = 99.99m;
    private static readonly Guid _messageId = Guid.Parse("0194e8a0-0000-7000-8000-000000000033");
    private static readonly Guid _basketId = Guid.Parse("0194e8a0-0000-7000-8000-000000000034");
    private static readonly Guid _orderId = Guid.Parse("0194e8a0-0000-7000-8000-000000000035");
    private static readonly DateTime _creationDate = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
    private Mock<IBasketRepository> _repositoryMock = null!;

    [Before(Test)]
    public void SetUp()
    {
        _repositoryMock = new();
    }

    [Test]
    public async Task GivenPlaceOrderCommand_WhenHandlingBasketDeletion_ThenShouldMatchProviderContracts()
    {
        // Arrange
        var command = new PlaceOrderCommand(_basketId, "Test User", Email, _orderId, TotalMoney)
        {
            Id = _messageId,
            CreationDate = _creationDate,
        };
        var handler = new PlaceOrderCommandHandler(_repositoryMock.Object);

        _repositoryMock
            .SetupSequence(x =>
                x.DeleteBasketAsync(_basketId.ToString(), It.IsAny<CancellationToken>())
            )
            .ReturnsAsync(true)
            .ReturnsAsync(false);

        // Act
        var completedMessage = await handler.Handle(command, CancellationToken.None);
        var failedMessage = await handler.Handle(command, CancellationToken.None);

        // Assert
        var completedEvent = (
            completedMessage as BasketDeletedCompleteIntegrationEvent
            ?? throw new InvalidOperationException("Expected basket deletion completion event.")
        ) with
        {
            Id = _messageId,
            CreationDate = _creationDate,
        };
        var failedEvent = (
            failedMessage as BasketDeletedFailedIntegrationEvent
            ?? throw new InvalidOperationException("Expected basket deletion failure event.")
        ) with
        {
            Id = _messageId,
            CreationDate = _creationDate,
        };

        PactTests.Helper.VerifyProviderMessages(
            "Basket",
            new Dictionary<string, Func<object>>
            {
                [PactTestHelper.GetMessageDescription<BasketDeletedCompleteIntegrationEvent>()] =
                    () => completedEvent,
                [PactTestHelper.GetMessageDescription<BasketDeletedFailedIntegrationEvent>()] =
                    () => failedEvent,
            }
        );

        _repositoryMock.Verify(
            x => x.DeleteBasketAsync(_basketId.ToString(), It.IsAny<CancellationToken>()),
            Times.Exactly(2)
        );
    }
}
