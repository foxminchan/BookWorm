using BookWorm.Contracts;
using BookWorm.Ordering.Domain.AggregatesModel.BuyerAggregate;
using BookWorm.Ordering.Domain.AggregatesModel.OrderAggregate;
using BookWorm.Ordering.Domain.Events;
using BookWorm.Ordering.Infrastructure;
using BookWorm.Testing.Pact;

namespace BookWorm.Ordering.ContractTests.Publishers;

[Category("PactProvider")]
public sealed class OrderStatusChangedToCompleteEventPublisherTests
{
    private const string FullName = "John Doe";
    private const string Email = "john.doe@example.com";
    private const decimal TotalMoney = 149.99m;
    private static readonly Guid _messageId = Guid.Parse("0194e8a0-0000-7000-8000-000000000025");
    private static readonly Guid _buyerId = Guid.Parse("0194e8a0-0000-7000-8000-000000000026");
    private static readonly Guid _bookId = Guid.Parse("0194e8a0-0000-7000-8000-000000000027");
    private static readonly Guid _orderId = Guid.Parse("0194e8a0-0000-7000-8000-000000000028");
    private static readonly DateTime _creationDate = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    [Test]
    public void GivenOrderDomainEvents_WhenMapped_ThenShouldMatchProviderContracts()
    {
        // Arrange
        var mapper = new EventMapper(new() { FullName = FullName, Email = Email });
        var nullContactMapper = new EventMapper(new());
        var order = new Order(
            BuyerId.From(_buyerId),
            null,
            [new(BookId.From(_bookId), 1, TotalMoney)]
        )
        {
            Id = OrderId.From(_orderId),
        };

        // Act & Assert
        PactTests.Helper.VerifyProviderMessages(
            "Ordering",
            new Dictionary<string, Func<object>>
            {
                [PactTestHelper.GetMessageDescription<UserCheckedOutIntegrationEvent>()] = () =>
                    (UserCheckedOutIntegrationEvent)
                        mapper.MapToIntegrationEvent(new OrderPlacedEvent(order)) with
                    {
                        Id = _messageId,
                        CreationDate = _creationDate,
                    },
                [
                    PactTestHelper.GetMessageDescription<UserCheckedOutIntegrationEvent>(
                        "nullable contact"
                    )
                ] = () =>
                    (UserCheckedOutIntegrationEvent)
                        nullContactMapper.MapToIntegrationEvent(new OrderPlacedEvent(order)) with
                    {
                        Id = _messageId,
                        CreationDate = _creationDate,
                    },
                [
                    PactTestHelper.GetMessageDescription<OrderStatusChangedToCancelIntegrationEvent>()
                ] = () =>
                    (OrderStatusChangedToCancelIntegrationEvent)
                        mapper.MapToIntegrationEvent(new OrderCancelledEvent(order)) with
                    {
                        Id = _messageId,
                        CreationDate = _creationDate,
                    },
                [
                    PactTestHelper.GetMessageDescription<OrderStatusChangedToCancelIntegrationEvent>(
                        "nullable contact"
                    )
                ] = () =>
                    (OrderStatusChangedToCancelIntegrationEvent)
                        nullContactMapper.MapToIntegrationEvent(new OrderCancelledEvent(order)) with
                    {
                        Id = _messageId,
                        CreationDate = _creationDate,
                    },
                [
                    PactTestHelper.GetMessageDescription<OrderStatusChangedToCompleteIntegrationEvent>()
                ] = () =>
                    (OrderStatusChangedToCompleteIntegrationEvent)
                        mapper.MapToIntegrationEvent(new OrderCompletedEvent(order)) with
                    {
                        Id = _messageId,
                        CreationDate = _creationDate,
                    },
                [
                    PactTestHelper.GetMessageDescription<OrderStatusChangedToCompleteIntegrationEvent>(
                        "nullable contact"
                    )
                ] = () =>
                    (OrderStatusChangedToCompleteIntegrationEvent)
                        nullContactMapper.MapToIntegrationEvent(new OrderCompletedEvent(order)) with
                    {
                        Id = _messageId,
                        CreationDate = _creationDate,
                    },
            }
        );
    }
}
