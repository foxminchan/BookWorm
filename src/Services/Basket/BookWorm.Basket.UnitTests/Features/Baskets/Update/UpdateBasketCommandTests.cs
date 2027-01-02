using System.Security.Claims;
using BookWorm.Basket.Domain.AggregatesModel.BasketAggregate;
using BookWorm.Basket.Domain.Exceptions;
using BookWorm.Basket.Features.Baskets.Update;
using BookWorm.Chassis.Exceptions;
using Mediator;

namespace BookWorm.Basket.UnitTests.Features.Baskets.Update;

internal sealed class UpdateBasketCommandTests
{
    [Test]
    [BasketAutoDataSource]
    internal async Task GivenExistingBasket_WhenHandlingUpdateCommand_ThenShouldCallUpdateBasketAsync(
        [Frozen] Mock<IBasketRepository> repositoryMock,
        Mock<ClaimsPrincipal> claimsPrincipalMock,
        UpdateBasketCommand command,
        CustomerBasket customerBasket
    )
    {
        // Arrange
        var userId = Guid.CreateVersion7().ToString();
        claimsPrincipalMock
            .Setup(x => x.FindFirst(ClaimTypes.NameIdentifier))
            .Returns(new Claim(ClaimTypes.NameIdentifier, userId));
        var handler = new UpdateBasketHandler(repositoryMock.Object, claimsPrincipalMock.Object);

        repositoryMock
            .Setup(x => x.GetBasketAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(customerBasket);
        repositoryMock
            .Setup(x => x.CreateOrUpdateBasketAsync(customerBasket, It.IsAny<CancellationToken>()))
            .ReturnsAsync(customerBasket);

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.ShouldBe(Unit.Value);
        repositoryMock.Verify(
            x => x.CreateOrUpdateBasketAsync(customerBasket, It.IsAny<CancellationToken>()),
            Times.Once
        );
    }

    [Test]
    [BasketAutoDataSource]
    internal async Task GivenRepositoryReturnsNull_WhenHandlingUpdateCommand_ThenShouldThrowBasketCreatedException(
        [Frozen] Mock<IBasketRepository> repositoryMock,
        Mock<ClaimsPrincipal> claimsPrincipalMock,
        UpdateBasketCommand command,
        CustomerBasket customerBasket
    )
    {
        // Arrange
        var userId = Guid.CreateVersion7().ToString();
        claimsPrincipalMock
            .Setup(x => x.FindFirst(ClaimTypes.NameIdentifier))
            .Returns(new Claim(ClaimTypes.NameIdentifier, userId));
        var handler = new UpdateBasketHandler(repositoryMock.Object, claimsPrincipalMock.Object);

        repositoryMock
            .Setup(x => x.GetBasketAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(customerBasket);
        repositoryMock
            .Setup(x => x.CreateOrUpdateBasketAsync(customerBasket, It.IsAny<CancellationToken>()))
            .ReturnsAsync((CustomerBasket?)null);

        // Act & Assert
        await Should.ThrowAsync<BasketCreatedException>(async () =>
            await handler.Handle(command, CancellationToken.None)
        );
    }

    [Test]
    [BasketAutoDataSource]
    internal async Task GivenNonExistingBasket_WhenHandlingUpdateCommand_ThenShouldThrowNotFoundException(
        [Frozen] Mock<IBasketRepository> repositoryMock,
        Mock<ClaimsPrincipal> claimsPrincipalMock,
        UpdateBasketCommand command
    )
    {
        // Arrange
        var userId = Guid.CreateVersion7().ToString();
        claimsPrincipalMock
            .Setup(x => x.FindFirst(ClaimTypes.NameIdentifier))
            .Returns(new Claim(ClaimTypes.NameIdentifier, userId));
        var handler = new UpdateBasketHandler(repositoryMock.Object, claimsPrincipalMock.Object);

        // Act & Assert
        var exception = await Should.ThrowAsync<NotFoundException>(async () =>
            await handler.Handle(command, CancellationToken.None)
        );
        exception.Message.ShouldBe($"CustomerBasket with id {userId} not found.");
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
    internal async Task GivenMissingUserId_WhenHandlingUpdateCommand_ThenShouldThrowUnauthorizedAccessException(
        [Frozen] Mock<IBasketRepository> repositoryMock,
        Mock<ClaimsPrincipal> claimsPrincipalMock,
        UpdateBasketCommand command
    )
    {
        // Arrange
        claimsPrincipalMock
            .Setup(x => x.FindFirst(ClaimTypes.NameIdentifier))
            .Returns((Claim?)null);
        var handler = new UpdateBasketHandler(repositoryMock.Object, claimsPrincipalMock.Object);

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
}
