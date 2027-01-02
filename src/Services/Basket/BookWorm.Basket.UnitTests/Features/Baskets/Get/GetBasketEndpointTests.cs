using BookWorm.Basket.Features.Baskets;
using BookWorm.Basket.Features.Baskets.Get;
using Mediator;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BookWorm.Basket.UnitTests.Features.Baskets.Get;

internal sealed class GetBasketEndpointTests
{
    [Test]
    [BasketAutoDataSource]
    internal async Task GivenValidRequest_WhenHandlingGetBasket_ThenShouldReturnOkWithBasket(
        [Frozen] Mock<ISender> senderMock,
        GetBasketEndpoint endpoint,
        CustomerBasketDto customerBasketDto
    )
    {
        // Arrange
        senderMock
            .Setup(x => x.Send(It.IsAny<GetBasketQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(customerBasketDto);

        // Act
        var result = await endpoint.HandleAsync(senderMock.Object, CancellationToken.None);

        // Assert
        result.ShouldNotBeNull();
        result.ShouldBeOfType<Ok<CustomerBasketDto>>();
        result.Value.ShouldBe(customerBasketDto);
        senderMock.Verify(
            x => x.Send(It.IsAny<GetBasketQuery>(), It.IsAny<CancellationToken>()),
            Times.Once
        );
    }

    [Test]
    [BasketAutoDataSource]
    internal async Task GivenSenderThrowsException_WhenHandlingGetBasket_ThenShouldPropagateException(
        [Frozen] Mock<ISender> senderMock,
        GetBasketEndpoint endpoint
    )
    {
        // Arrange
        var expectedException = new InvalidOperationException("Test exception");

        senderMock
            .Setup(x => x.Send(It.IsAny<GetBasketQuery>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(expectedException);

        // Act
        var act = async () => await endpoint.HandleAsync(senderMock.Object, CancellationToken.None);

        // Assert
        var exception = await act.ShouldThrowAsync<InvalidOperationException>();
        exception.Message.ShouldBe("Test exception");
    }
}
