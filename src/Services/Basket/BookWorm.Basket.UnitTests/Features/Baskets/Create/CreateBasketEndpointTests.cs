using BookWorm.Basket.Domain.ValueObjects;
using BookWorm.Basket.Features.Baskets.Create;
using Mediator;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;

namespace BookWorm.Basket.UnitTests.Features.Baskets.Create;

internal sealed class CreateBasketEndpointTests
{
    [Test]
    [BasketAutoDataSource]
    internal async Task GivenValidCommand_WhenHandlingRequest_ThenShouldCallMediator(
        [Frozen] Mock<ISender> senderMock,
        CreateBasketEndpoint endpoint,
        CreateBasketCommand command,
        CustomerId expectedBasketId,
        LinkGenerator linkGenerator
    )
    {
        // Arrange
        senderMock
            .Setup(x => x.Send(command, It.IsAny<CancellationToken>()))
            .ReturnsAsync(expectedBasketId);

        // Act
        await endpoint.HandleAsync(command, senderMock.Object, linkGenerator);

        // Assert
        senderMock.Verify(x => x.Send(command, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    [BasketAutoDataSource]
    internal async Task GivenValidCommand_WhenHandlingRequest_ThenShouldReturnCreatedResult(
        [Frozen] Mock<ISender> senderMock,
        CreateBasketEndpoint endpoint,
        CreateBasketCommand command,
        CustomerId expectedBasketId,
        LinkGenerator linkGenerator
    )
    {
        // Arrange
        senderMock
            .Setup(x => x.Send(command, It.IsAny<CancellationToken>()))
            .ReturnsAsync(expectedBasketId);

        // Act
        var result = await endpoint.HandleAsync(command, senderMock.Object, linkGenerator);

        // Assert
        result.ShouldBeOfType<Created<CustomerId>>();
        result.Value.ShouldBe(expectedBasketId);
    }

    [Test]
    [BasketAutoDataSource]
    internal async Task GivenMediatrThrowsException_WhenHandlingRequest_ThenShouldPropagateException(
        [Frozen] Mock<ISender> senderMock,
        CreateBasketEndpoint endpoint,
        CreateBasketCommand command,
        LinkGenerator linkGenerator
    )
    {
        // Arrange
        var expectedException = new InvalidOperationException("Test exception");
        senderMock
            .Setup(x => x.Send(command, It.IsAny<CancellationToken>()))
            .ThrowsAsync(expectedException);

        // Act
        var act = () => endpoint.HandleAsync(command, senderMock.Object, linkGenerator);

        // Assert
        var exception = await act.ShouldThrowAsync<InvalidOperationException>();
        exception.Message.ShouldBe("Test exception");
    }
}
