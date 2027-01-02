using BookWorm.Basket.Features.Baskets.Delete;
using Mediator;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BookWorm.Basket.UnitTests.Features.Baskets.Delete;

internal sealed class DeleteBasketEndpointTests
{
    [Test]
    [BasketAutoDataSource]
    internal async Task GivenValidRequest_WhenHandlingDeleteBasket_ThenShouldSendDeleteBasketCommand(
        [Frozen] Mock<ISender> senderMock,
        DeleteBasketEndpoint endpoint
    )
    {
        // Arrange
        senderMock
            .Setup(x => x.Send(It.IsAny<DeleteBasketCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Unit.Value);

        // Act
        var result = await endpoint.HandleAsync(senderMock.Object);

        // Assert
        senderMock.Verify(
            x => x.Send(It.IsAny<DeleteBasketCommand>(), It.IsAny<CancellationToken>()),
            Times.Once
        );
        result.ShouldBeOfType<NoContent>();
    }

    [Test]
    [BasketAutoDataSource]
    internal async Task GivenException_WhenHandlingDeleteBasket_ThenShouldPropagateException(
        [Frozen] Mock<ISender> senderMock,
        DeleteBasketEndpoint endpoint
    )
    {
        // Arrange
        var expectedException = new InvalidOperationException("Test exception");
        senderMock
            .Setup(x => x.Send(It.IsAny<DeleteBasketCommand>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(expectedException);

        // Act
        var act = async () => await endpoint.HandleAsync(senderMock.Object);

        // Assert
        var exception = await act.ShouldThrowAsync<InvalidOperationException>();
        exception.Message.ShouldBe("Test exception");
    }
}
