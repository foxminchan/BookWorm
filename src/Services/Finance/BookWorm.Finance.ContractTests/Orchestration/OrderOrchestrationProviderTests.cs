using BookWorm.Contracts;
using BookWorm.Finance.Domain.AggregatesModel.OrderAggregate;
using BookWorm.Finance.Features.Orders.Orchestration.Extensions;
using BookWorm.Testing.Pact;
using Microsoft.DurableTask;

namespace BookWorm.Finance.ContractTests.Orchestration;

[Category("PactProvider")]
public sealed class OrderOrchestrationProviderTests
{
    private const string FullName = "John Doe";
    private const string Email = "john.doe@example.com";
    private const decimal TotalMoney = 99.99m;
    private static readonly Guid _orderId = Guid.Parse("0194e8a0-0000-7000-8000-000000000013");
    private static readonly Guid _basketId = Guid.Parse("0194e8a0-0000-7000-8000-000000000014");
    private static readonly Guid _eventId = Guid.Parse("0194e8a0-0000-7000-8000-000000000015");
    private static readonly DateTime _utcNow = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    [Test]
    public void GivenOrderOrchestration_WhenBuildingIntegrationCommands_ThenShouldMatchProviderContracts()
    {
        var contextMock = new Mock<TaskOrchestrationContext>();
        contextMock.Setup(x => x.NewGuid()).Returns(_eventId);
        contextMock.Setup(x => x.CurrentUtcDateTime).Returns(_utcNow);

        var order = Order.Place(
            _orderId,
            _basketId,
            new(FullName, Email),
            Money.Of(TotalMoney),
            3,
            _utcNow
        );

        var orderWithNullContact = Order.Place(
            _orderId,
            _basketId,
            new(null, null),
            Money.Of(TotalMoney),
            3,
            _utcNow
        );

        PactTests.Helper.VerifyProviderMessages(
            "Finance",
            new Dictionary<string, Func<object>>
            {
                [PactTestHelper.GetMessageDescription<PlaceOrderCommand>()] = () =>
                    order.ToPlaceOrderCommand(contextMock.Object),
                [PactTestHelper.GetMessageDescription<PlaceOrderCommand>("nullable contact")] =
                    () => orderWithNullContact.ToPlaceOrderCommand(contextMock.Object),
                [PactTestHelper.GetMessageDescription<DeleteBasketCompleteCommand>()] = () =>
                    order.ToDeleteBasketCompleteCommand(contextMock.Object),
                [PactTestHelper.GetMessageDescription<DeleteBasketFailedCommand>()] = () =>
                    order.ToDeleteBasketFailedCommand(contextMock.Object),
                [
                    PactTestHelper.GetMessageDescription<DeleteBasketFailedCommand>(
                        "nullable email"
                    )
                ] = () => orderWithNullContact.ToDeleteBasketFailedCommand(contextMock.Object),
                [PactTestHelper.GetMessageDescription<CompleteOrderCommand>()] = () =>
                    order.ToCompleteOrderCommand(contextMock.Object),
                [PactTestHelper.GetMessageDescription<CompleteOrderCommand>("nullable contact")] =
                    () => orderWithNullContact.ToCompleteOrderCommand(contextMock.Object),
                [PactTestHelper.GetMessageDescription<CancelOrderCommand>()] = () =>
                    order.ToCancelOrderCommand(contextMock.Object),
                [PactTestHelper.GetMessageDescription<CancelOrderCommand>("nullable contact")] =
                    () => orderWithNullContact.ToCancelOrderCommand(contextMock.Object),
            }
        );
    }
}
