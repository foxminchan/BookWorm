using BookWorm.Ordering.Domain.AggregatesModel.OrderAggregate;
using BookWorm.Ordering.Features.Orders;
using BookWorm.Ordering.Features.Orders.Get;
using Mediator;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BookWorm.Ordering.UnitTests.Features.Orders.Get;

internal sealed class GetOrderEndpointTests
{
    [Test]
    [OrderingAutoDataSource]
    internal async Task GivenValidOrderId_WhenHandlingGetOrderRequest_ThenShouldReturnOrderDetail(
        [Frozen] Mock<ISender> senderMock,
        GetOrderEndpoint endpoint,
        OrderId orderId,
        OrderDetailDto orderDetailDto
    )
    {
        // Arrange
        senderMock
            .Setup(x =>
                x.Send(It.Is<GetOrderQuery>(q => q.Id == orderId), It.IsAny<CancellationToken>())
            )
            .ReturnsAsync(orderDetailDto);

        // Act
        var result = await endpoint.HandleAsync(orderId, senderMock.Object);

        // Assert
        result.ShouldNotBeNull();
        result.ShouldBeOfType<Ok<OrderDetailDto>>();
        result.Value.ShouldBe(orderDetailDto);
        senderMock.Verify(
            x => x.Send(It.Is<GetOrderQuery>(q => q.Id == orderId), It.IsAny<CancellationToken>()),
            Times.Once
        );
    }

    [Test]
    [OrderingAutoDataSource]
    internal async Task GivenSender_WhenHandlingGetOrderRequest_ThenShouldSendCorrectQuery(
        [Frozen] Mock<ISender> senderMock,
        GetOrderEndpoint endpoint,
        OrderId orderId,
        OrderDetailDto orderDetailDto
    )
    {
        // Arrange
        senderMock
            .Setup(x => x.Send(It.IsAny<GetOrderQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(orderDetailDto);

        // Act
        await endpoint.HandleAsync(orderId, senderMock.Object);

        // Assert
        senderMock.Verify(
            x => x.Send(It.Is<GetOrderQuery>(q => q.Id == orderId), It.IsAny<CancellationToken>()),
            Times.Once
        );
    }
}
