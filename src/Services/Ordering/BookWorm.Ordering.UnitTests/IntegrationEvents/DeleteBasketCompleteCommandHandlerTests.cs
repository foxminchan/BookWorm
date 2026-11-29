using BookWorm.Contracts;
using BookWorm.Ordering.Domain.AggregatesModel.BuyerAggregate;
using BookWorm.Ordering.Domain.AggregatesModel.OrderAggregate;
using BookWorm.Ordering.Features.Orders.Create;
using BookWorm.Ordering.IntegrationEvents.EventHandlers;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;

namespace BookWorm.Ordering.UnitTests.IntegrationEvents;

public sealed class DeleteBasketCompleteCommandHandlerTests
{
    private readonly DeleteBasketCompleteCommandHandler _handler;
    private readonly Mock<ILogger<DeleteBasketCompleteCommandHandler>> _loggerMock = new();

    public DeleteBasketCompleteCommandHandlerTests()
    {
        _handler = new(_loggerMock.Object);
    }

    [Test]
    public async Task GivenValidCommand_WhenHandling_ThenShouldCompleteWithoutThrowing()
    {
        var command = new DeleteBasketCompleteCommand(Guid.CreateVersion7(), 199.99m);

        await Should.NotThrowAsync(() => _handler.Handle(command, CancellationToken.None));
    }

    [Test]
    public async Task GivenOrderExistsAndCacheConfigured_WhenHandling_ThenShouldClearPendingCheckoutMarker()
    {
        var orderId = Guid.CreateVersion7();
        var buyerId = BuyerId.From(Guid.CreateVersion7());
        var order = new Order(buyerId, null, []);
        var repositoryMock = new Mock<IOrderRepository>();
        var cacheMock = new Mock<IDistributedCache>();

        repositoryMock
            .Setup(x => x.GetByIdAsync(orderId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(order);

        var handler = new DeleteBasketCompleteCommandHandler(
            _loggerMock.Object,
            repositoryMock.Object,
            cacheMock.Object
        );

        await handler.Handle(new(orderId, 199.99m), CancellationToken.None);

        cacheMock.Verify(
            x =>
                x.RemoveAsync(
                    CreateOrderHandler.PendingCheckoutKey(buyerId.ToString()),
                    CancellationToken.None
                ),
            Times.Once
        );
    }
}
