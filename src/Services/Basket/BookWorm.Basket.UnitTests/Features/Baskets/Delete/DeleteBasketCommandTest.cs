using System.Security.Claims;
using BookWorm.Basket.Domain.AggregatesModel.BasketAggregate;
using BookWorm.Basket.Features.Baskets.Delete;
using BookWorm.Chassis.Exceptions;
using Mediator;

namespace BookWorm.Basket.UnitTests.Features.Baskets.Delete;

public sealed class DeleteBasketCommandTest
{
    private Mock<ClaimsPrincipal> _claimsPrincipalMock = null!;
    private DeleteBasketHandler _handler = null!;
    private Mock<IBasketRepository> _repositoryMock = null!;
    private string _userId = null!;

    [Before(Test)]
    public void Setup()
    {
        _userId = Guid.CreateVersion7().ToString();

        _repositoryMock = new();
        _claimsPrincipalMock = new();

        var claim = new Claim(ClaimTypes.NameIdentifier, _userId);
        _claimsPrincipalMock.Setup(x => x.FindFirst(ClaimTypes.NameIdentifier)).Returns(claim);

        _handler = new(_repositoryMock.Object, _claimsPrincipalMock.Object);
    }

    [Test]
    public void GivenDeleteBasketCommand_WhenCreating_ThenShouldBeOfCorrectType()
    {
        // Act
        var command = new DeleteBasketCommand();

        // Assert
        command.ShouldBeAssignableTo<ICommand<Unit>>();
    }

    [Test]
    public void GivenDeleteBasketCommand_WhenComparingEquality_ThenShouldBeEqual()
    {
        // Arrange
        var command1 = new DeleteBasketCommand();
        var command2 = new DeleteBasketCommand();

        // Act & Assert
        command1.ShouldBe(command2);
        (command1 == command2).ShouldBeTrue();
        command1.GetHashCode().ShouldBe(command2.GetHashCode());
    }

    [Test]
    public void GivenDeleteBasketCommand_WhenCallingToString_ThenShouldReturnExpectedFormat()
    {
        // Arrange
        var command = new DeleteBasketCommand();

        // Act
        var result = command.ToString();

        // Assert
        result.ShouldNotBeNullOrWhiteSpace();
        result.ShouldContain(nameof(DeleteBasketCommand));
    }

    [Test]
    public async Task GivenExistingBasket_WhenHandlingDeleteCommand_ThenShouldCallDeleteBasketAsync()
    {
        // Arrange
        var command = new DeleteBasketCommand();

        _repositoryMock
            .Setup(x => x.DeleteBasketAsync(_userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.ShouldBe(Unit.Value);
        _repositoryMock.Verify(
            x => x.DeleteBasketAsync(_userId, It.IsAny<CancellationToken>()),
            Times.Once
        );
    }

    [Test]
    public async Task GivenNonExistingBasket_WhenHandlingDeleteCommand_ThenShouldThrowNotFoundException()
    {
        // Arrange
        var command = new DeleteBasketCommand();

        _repositoryMock
            .Setup(x => x.DeleteBasketAsync(_userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        // Act & Assert
        var exception = await Should.ThrowAsync<NotFoundException>(async () =>
            await _handler.Handle(command, CancellationToken.None)
        );
        exception.Message.ShouldBe($"CustomerBasket with id {_userId} not found.");
        _repositoryMock.Verify(
            x => x.DeleteBasketAsync(_userId, It.IsAny<CancellationToken>()),
            Times.Once
        );
    }

    [Test]
    public async Task GivenEmptyUserId_WhenHandlingDeleteCommand_ThenShouldThrowNotFoundException()
    {
        // Arrange
        var command = new DeleteBasketCommand();

        _claimsPrincipalMock
            .Setup(x => x.FindFirst(ClaimTypes.NameIdentifier))
            .Returns((Claim?)null);

        // Act & Assert
        var exception = await Should.ThrowAsync<UnauthorizedAccessException>(async () =>
            await _handler.Handle(command, CancellationToken.None)
        );
        exception.Message.ShouldBe("User is not authenticated.");
        _repositoryMock.Verify(
            x => x.DeleteBasketAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never
        );
    }

    [Test]
    public void GivenDeleteBasketCommand_WhenUsingWithExpression_ThenShouldCreateIdenticalCopy()
    {
        // Arrange
        var original = new DeleteBasketCommand();

        // Act
        var copy = original with { };

        // Assert
        copy.ShouldBe(original);
        copy.ShouldNotBeSameAs(original);
    }
}
