using System.Security.Claims;
using BookWorm.Basket.Domain.AggregatesModel.BasketAggregate;
using BookWorm.Basket.Features.Baskets;
using BookWorm.Basket.Features.Baskets.Get;
using BookWorm.Basket.UnitTests.Fakers;
using BookWorm.Chassis.Exceptions;
using Mediator;

namespace BookWorm.Basket.UnitTests.Features.Baskets.Get;

public sealed class GetBasketQueryTests
{
    private CustomerBasket _basket = null!;
    private Mock<ClaimsPrincipal> _claimsPrincipalMock = null!;
    private GetBasketHandler _handler = null!;
    private Mock<IBasketRepository> _repositoryMock = null!;
    private string _userId = null!;

    [Before(Test)]
    public void Setup()
    {
        _userId = Guid.CreateVersion7().ToString();
        _basket = new CustomerBasketFaker().Generate()[0];
        _claimsPrincipalMock = new();
        _repositoryMock = new();

        var claim = new Claim(ClaimTypes.NameIdentifier, _userId);
        _claimsPrincipalMock.Setup(x => x.FindFirst(ClaimTypes.NameIdentifier)).Returns(claim);

        _handler = new(_repositoryMock.Object, _claimsPrincipalMock.Object);
    }

    [Test]
    public void GivenGetBasketQuery_WhenCreating_ThenShouldBeOfCorrectType()
    {
        // Act
        var query = new GetBasketQuery();

        // Assert
        query.ShouldBeAssignableTo<IQuery<CustomerBasketDto>>();
    }

    [Test]
    public async Task GivenValidUserId_WhenHandling_ThenShouldReturnBasket()
    {
        // Arrange
        var query = new GetBasketQuery();

        _repositoryMock
            .Setup(r => r.GetBasketAsync(_userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(_basket);

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.ShouldNotBeNull();
        result.Id.ShouldBe(_basket.Id);
        result.Items.Count.ShouldBe(_basket.Items.Count);

        // Verify quantities are preserved by matching items
        var basketItemsArray = _basket.Items.ToArray();
        for (var i = 0; i < result.Items.Count; i++)
        {
            result.Items[i].Quantity.ShouldBe(basketItemsArray[i].Quantity);
        }

        _repositoryMock.Verify(
            r => r.GetBasketAsync(_userId, It.IsAny<CancellationToken>()),
            Times.Once
        );
    }

    [Test]
    public async Task GivenMissingUserId_WhenHandling_ThenShouldThrowNotFoundException()
    {
        // Arrange
        var query = new GetBasketQuery();

        _claimsPrincipalMock
            .Setup(x => x.FindFirst(ClaimTypes.NameIdentifier))
            .Returns((Claim?)null);

        // Act
        var exception = await Should.ThrowAsync<UnauthorizedAccessException>(async () =>
            await _handler.Handle(query, CancellationToken.None)
        );

        // Assert
        exception.Message.ShouldBe("User is not authenticated.");
        _repositoryMock.Verify(
            r => r.GetBasketAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never
        );
    }

    [Test]
    public async Task GivenNonExistentBasket_WhenHandling_ThenShouldThrowNotFoundException()
    {
        // Arrange
        var query = new GetBasketQuery();

        _repositoryMock
            .Setup(r => r.GetBasketAsync(_userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((CustomerBasket?)null);

        // Act
        var exception = await Should.ThrowAsync<NotFoundException>(async () =>
            await _handler.Handle(query, CancellationToken.None)
        );

        // Assert
        exception.Message.ShouldBe($"CustomerBasket with id {_userId} not found.");
        _repositoryMock.Verify(
            r => r.GetBasketAsync(_userId, It.IsAny<CancellationToken>()),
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
