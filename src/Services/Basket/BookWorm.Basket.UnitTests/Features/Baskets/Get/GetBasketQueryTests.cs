using System.Security.Claims;
using BookWorm.Basket.Domain.AggregatesModel.BasketAggregate;
using BookWorm.Basket.Features.Baskets;
using BookWorm.Basket.Features.Baskets.Get;
using BookWorm.Chassis.Exceptions;
using Mediator;

namespace BookWorm.Basket.UnitTests.Features.Baskets.Get;

internal sealed class GetBasketQueryTests
{
    [Test]
    public void GivenGetBasketQuery_WhenCreating_ThenShouldBeOfCorrectType()
    {
        // Act
        var query = new GetBasketQuery();

        // Assert
        query.ShouldBeAssignableTo<IQuery<CustomerBasketDto>>();
    }

    [Test]
    [BasketAutoDataSource]
    internal async Task GivenValidUserId_WhenHandling_ThenShouldReturnBasket(
        [Frozen] Mock<IBasketRepository> repositoryMock,
        Mock<ClaimsPrincipal> claimsPrincipalMock,
        CustomerBasket basket
    )
    {
        // Arrange
        var userId = Guid.CreateVersion7().ToString();
        claimsPrincipalMock
            .Setup(x => x.FindFirst(ClaimTypes.NameIdentifier))
            .Returns(new Claim(ClaimTypes.NameIdentifier, userId));
        var handler = new GetBasketHandler(repositoryMock.Object, claimsPrincipalMock.Object);

        var query = new GetBasketQuery();

        repositoryMock
            .Setup(r => r.GetBasketAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(basket);

        // Act
        var result = await handler.Handle(query, CancellationToken.None);

        // Assert
        result.ShouldNotBeNull();
        result.Id.ShouldBe(basket.Id);
        result.Items.Count.ShouldBe(basket.Items.Count);

        var basketItemsArray = basket.Items.ToArray();
        for (var i = 0; i < result.Items.Count; i++)
        {
            result.Items[i].Quantity.ShouldBe(basketItemsArray[i].Quantity);
        }

        repositoryMock.Verify(
            r => r.GetBasketAsync(userId, It.IsAny<CancellationToken>()),
            Times.Once
        );
    }

    [Test]
    [BasketAutoDataSource]
    internal async Task GivenMissingUserId_WhenHandling_ThenShouldThrowNotFoundException(
        [Frozen] Mock<IBasketRepository> repositoryMock,
        Mock<ClaimsPrincipal> claimsPrincipalMock
    )
    {
        // Arrange
        var query = new GetBasketQuery();

        claimsPrincipalMock
            .Setup(x => x.FindFirst(ClaimTypes.NameIdentifier))
            .Returns((Claim?)null);
        var handler = new GetBasketHandler(repositoryMock.Object, claimsPrincipalMock.Object);

        // Act
        var exception = await Should.ThrowAsync<UnauthorizedAccessException>(async () =>
            await handler.Handle(query, CancellationToken.None)
        );

        // Assert
        exception.Message.ShouldBe("User is not authenticated.");
        repositoryMock.Verify(
            r => r.GetBasketAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never
        );
    }

    [Test]
    [BasketAutoDataSource]
    internal async Task GivenNonExistentBasket_WhenHandling_ThenShouldThrowNotFoundException(
        [Frozen] Mock<IBasketRepository> repositoryMock,
        Mock<ClaimsPrincipal> claimsPrincipalMock
    )
    {
        // Arrange
        var userId = Guid.CreateVersion7().ToString();
        claimsPrincipalMock
            .Setup(x => x.FindFirst(ClaimTypes.NameIdentifier))
            .Returns(new Claim(ClaimTypes.NameIdentifier, userId));
        var handler = new GetBasketHandler(repositoryMock.Object, claimsPrincipalMock.Object);

        var query = new GetBasketQuery();

        repositoryMock
            .Setup(r => r.GetBasketAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((CustomerBasket?)null);

        // Act
        var exception = await Should.ThrowAsync<NotFoundException>(async () =>
            await handler.Handle(query, CancellationToken.None)
        );

        // Assert
        exception.Message.ShouldBe($"CustomerBasket with id {userId} not found.");
        repositoryMock.Verify(
            r => r.GetBasketAsync(userId, It.IsAny<CancellationToken>()),
            Times.Once
        );
    }

    [Test]
    public void GivenTwoGetBasketQueries_WhenComparing_ThenShouldBeEqual()
    {
        // Arrange
        var query1 = new GetBasketQuery();
        var query2 = new GetBasketQuery();

        // Act & Assert
        query1.ShouldBe(query2);
        query1.GetHashCode().ShouldBe(query2.GetHashCode());
    }

    [Test]
    public void GivenTwoGetBasketQueries_WhenCallingToString_ThenShouldReturnStringRepresentation()
    {
        // Arrange
        var query = new GetBasketQuery();

        // Act
        var result = query.ToString();

        // Assert
        result.ShouldNotBeNull();
        result.ShouldNotBeEmpty();
        result.ShouldContain(nameof(GetBasketQuery));
    }

    [Test]
    public void GivenGetBasketQuery_WhenUsingWithExpression_ThenShouldCreateIdenticalCopy()
    {
        // Arrange
        var original = new GetBasketQuery();

        // Act
        var copy = original with { };

        // Assert
        copy.ShouldBe(original);
        copy.ShouldNotBeSameAs(original);
    }
}
