using BookWorm.Basket.Features.Baskets;
using BookWorm.Basket.Features.Baskets.Update;
using Mediator;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BookWorm.Basket.UnitTests.Features.Baskets.Update;

public sealed class UpdateBasketEndpointTests
{
    private UpdateBasketEndpoint _endpoint = null!;
    private Mock<ISender> _senderMock = null!;

    [Before(Test)]
    public void Setup()
    {
        _endpoint = new();
        _senderMock = new();
    }

    [Test]
    public async Task GivenValidCommand_WhenHandlingRequest_ThenShouldCallSenderAndReturnNoContent()
    {
        // Arrange
        var command = new UpdateBasketCommand([new("item1", 1), new("item2", 2)]);

        _senderMock
            .Setup(s => s.Send(command, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Unit.Value);

        // Act
        var result = await _endpoint.HandleAsync(command, _senderMock.Object);

        // Assert
        result.ShouldBeOfType<NoContent>();
        _senderMock.Verify(s => s.Send(command, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task GivenSenderThrowsException_WhenHandlingRequest_ThenShouldPropagateException()
    {
        // Arrange
        var command = new UpdateBasketCommand([]);
        var expectedException = new InvalidOperationException("Test exception");

        _senderMock
            .Setup(s => s.Send(command, It.IsAny<CancellationToken>()))
            .ThrowsAsync(expectedException);

        // Act
        var act = async () => await _endpoint.HandleAsync(command, _senderMock.Object);

        // Assert
        var exception = await act.ShouldThrowAsync<InvalidOperationException>();
        exception.Message.ShouldBe("Test exception");
    }

    [Test]
    public async Task GivenEmptyItemsList_WhenHandlingRequest_ThenShouldCallSenderWithCorrectCommand()
    {
        // Arrange
        List<BasketItemRequest> items = [];
        var command = new UpdateBasketCommand(items);

        _senderMock
            .Setup(s => s.Send(It.IsAny<UpdateBasketCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Unit.Value);

        // Act
        await _endpoint.HandleAsync(command, _senderMock.Object);

        // Assert
        _senderMock.Verify(
            s =>
                s.Send(
                    It.Is<UpdateBasketCommand>(c => c.Items == items),
                    It.IsAny<CancellationToken>()
                ),
            Times.Once
        );
    }
}
