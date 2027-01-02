using BookWorm.Basket.Features.Baskets;
using BookWorm.Basket.Features.Baskets.Update;
using Mediator;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BookWorm.Basket.UnitTests.Features.Baskets.Update;

internal sealed class UpdateBasketEndpointTests
{
    [Test]
    [BasketAutoDataSource]
    internal async Task GivenValidCommand_WhenHandlingRequest_ThenShouldCallSenderAndReturnNoContent(
        [Frozen] Mock<ISender> senderMock,
        UpdateBasketEndpoint endpoint,
        UpdateBasketCommand command
    )
    {
        // Arrange
        senderMock
            .Setup(s => s.Send(command, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Unit.Value);

        // Act
        var result = await endpoint.HandleAsync(command, senderMock.Object);

        // Assert
        result.ShouldBeOfType<NoContent>();
        senderMock.Verify(s => s.Send(command, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    [BasketAutoDataSource]
    internal async Task GivenSenderThrowsException_WhenHandlingRequest_ThenShouldPropagateException(
        [Frozen] Mock<ISender> senderMock,
        UpdateBasketEndpoint endpoint
    )
    {
        // Arrange
        var command = new UpdateBasketCommand([]);
        var expectedException = new InvalidOperationException("Test exception");

        senderMock
            .Setup(s => s.Send(command, It.IsAny<CancellationToken>()))
            .ThrowsAsync(expectedException);

        // Act
        var act = async () => await endpoint.HandleAsync(command, senderMock.Object);

        // Assert
        var exception = await act.ShouldThrowAsync<InvalidOperationException>();
        exception.Message.ShouldBe("Test exception");
    }

    [Test]
    [BasketAutoDataSource]
    internal async Task GivenEmptyItemsList_WhenHandlingRequest_ThenShouldCallSenderWithCorrectCommand(
        [Frozen] Mock<ISender> senderMock,
        UpdateBasketEndpoint endpoint
    )
    {
        // Arrange
        List<BasketItemRequest> items = [];
        var command = new UpdateBasketCommand(items);

        senderMock
            .Setup(s => s.Send(It.IsAny<UpdateBasketCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Unit.Value);

        // Act
        await endpoint.HandleAsync(command, senderMock.Object);

        // Assert
        senderMock.Verify(
            s =>
                s.Send(
                    It.Is<UpdateBasketCommand>(c => c.Items == items),
                    It.IsAny<CancellationToken>()
                ),
            Times.Once
        );
    }
}
