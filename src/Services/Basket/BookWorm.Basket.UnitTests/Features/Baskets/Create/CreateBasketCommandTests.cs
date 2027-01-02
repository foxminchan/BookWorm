using System.Security.Claims;
using BookWorm.Basket.Domain.AggregatesModel.BasketAggregate;
using BookWorm.Basket.Domain.Exceptions;
using BookWorm.Basket.Domain.ValueObjects;
using BookWorm.Basket.Features.Baskets.Create;

namespace BookWorm.Basket.UnitTests.Features.Baskets.Create;

internal sealed class CreateBasketCommandTests
{
    [Test]
    [BasketAutoDataSource]
    internal async Task GivenValidCommand_WhenRepositoryReturnsNull_ThenShouldThrowException(
        [Frozen] Mock<IBasketRepository> repositoryMock,
        Mock<ClaimsPrincipal> claimsPrincipalMock,
        CreateBasketCommand command,
        string userId
    )
    {
        // Arrange
        claimsPrincipalMock
            .Setup(x => x.FindFirst(ClaimTypes.NameIdentifier))
            .Returns(new Claim(ClaimTypes.NameIdentifier, userId));
        var handler = new CreateBasketHandler(repositoryMock.Object, claimsPrincipalMock.Object);

        repositoryMock
            .Setup(x =>
                x.CreateOrUpdateBasketAsync(
                    It.IsAny<CustomerBasket>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync((CustomerBasket)null!);

        // Act & Assert
        var exception = await Should.ThrowAsync<BasketCreatedException>(async () =>
            await handler.Handle(command, CancellationToken.None)
        );
        exception.Message.ShouldBe("Failed to create the basket.");
        repositoryMock.Verify(
            x =>
                x.CreateOrUpdateBasketAsync(
                    It.Is<CustomerBasket>(b =>
                        b.Id == CustomerId.From(userId) && b.Items.Count == command.Items.Count
                    ),
                    It.IsAny<CancellationToken>()
                ),
            Times.Once
        );
    }

    [Test]
    [BasketAutoDataSource]
    internal async Task GivenValidCommand_WhenUserIdIsEmpty_ThenShouldThrowNotFoundException(
        [Frozen] Mock<IBasketRepository> repositoryMock,
        Mock<ClaimsPrincipal> claimsPrincipalMock,
        CreateBasketCommand command
    )
    {
        // Arrange
        claimsPrincipalMock
            .Setup(x => x.FindFirst(ClaimTypes.NameIdentifier))
            .Returns((Claim?)null);
        var handler = new CreateBasketHandler(repositoryMock.Object, claimsPrincipalMock.Object);

        // Act & Assert
        var exception = await Should.ThrowAsync<UnauthorizedAccessException>(async () =>
            await handler.Handle(command, CancellationToken.None)
        );
        exception.Message.ShouldBe("User is not authenticated.");
        repositoryMock.Verify(
            x =>
                x.CreateOrUpdateBasketAsync(
                    It.IsAny<CustomerBasket>(),
                    It.IsAny<CancellationToken>()
                ),
            Times.Never
        );
    }

    [Test]
    [BasketAutoDataSource]
    internal async Task GivenValidCommand_WhenValidRequest_ThenShouldReturnBasketId(
        [Frozen] Mock<IBasketRepository> repositoryMock,
        Mock<ClaimsPrincipal> claimsPrincipalMock,
        CreateBasketCommand command,
        CustomerBasket basket,
        string userId
    )
    {
        // Arrange
        claimsPrincipalMock
            .Setup(x => x.FindFirst(ClaimTypes.NameIdentifier))
            .Returns(new Claim(ClaimTypes.NameIdentifier, userId));
        var handler = new CreateBasketHandler(repositoryMock.Object, claimsPrincipalMock.Object);

        repositoryMock
            .Setup(x =>
                x.CreateOrUpdateBasketAsync(
                    It.IsAny<CustomerBasket>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(basket);

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.ShouldBe(basket.Id);
        repositoryMock.Verify(
            x =>
                x.CreateOrUpdateBasketAsync(
                    It.Is<CustomerBasket>(b =>
                        b.Id == CustomerId.From(userId) && b.Items.Count == command.Items.Count
                    ),
                    It.IsAny<CancellationToken>()
                ),
            Times.Once
        );
    }
}
