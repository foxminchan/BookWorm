using BookWorm.Basket.Features.Baskets;
using BookWorm.Basket.Features.Baskets.Create;
using FluentValidation.TestHelper;

namespace BookWorm.Basket.UnitTests.Features.Baskets.Create;

public sealed class CreateBasketValidatorTests
{
    private readonly CreateBasketValidator _validator = new();

    [Test]
    public void GivenValidItems_WhenValidating_ThenShouldNotHaveValidationErrors()
    {
        // Arrange
        var command = new CreateBasketCommand([
            new(Guid.CreateVersion7().ToString(), 1),
            new(Guid.CreateVersion7().ToString(), 2),
        ]);

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Test]
    public void GivenEmptyItemsList_WhenValidating_ThenShouldHaveValidationError()
    {
        // Arrange
        var command = new CreateBasketCommand([]);

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.Items);
    }

    [Test]
    public void GivenNullItemsList_WhenValidating_ThenShouldHaveValidationError()
    {
        // Arrange
        var command = new CreateBasketCommand(null!);

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.Items);
    }

    [Test]
    public void GivenItemWithEmptyId_WhenValidating_ThenShouldHaveValidationError()
    {
        // Arrange
        var command = new CreateBasketCommand([new(string.Empty, 1)]);

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldHaveValidationErrorFor("Items[0].Id");
    }

    [Test]
    [Arguments(0)]
    [Arguments(-1)]
    public void GivenItemWithInvalidQuantity_WhenValidating_ThenShouldHaveValidationError(
        int invalidQuantity
    )
    {
        // Arrange
        var command = new CreateBasketCommand([new("item1", invalidQuantity)]);

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldHaveValidationErrorFor("Items[0].Quantity");
    }

    [Test]
    public void GivenMultipleValidationErrors_WhenValidating_ThenShouldHaveAllValidationErrors()
    {
        // Arrange
        var command = new CreateBasketCommand([new(string.Empty, 0), new("item2", -1)]);

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldHaveValidationErrorFor("Items[0].Id");
        result.ShouldHaveValidationErrorFor("Items[0].Quantity");
        result.ShouldHaveValidationErrorFor("Items[1].Quantity");
    }

    [Test]
    public void GivenTooManyDistinctItems_WhenValidating_ThenShouldHaveValidationError()
    {
        // Arrange
        var items = Enumerable
            .Range(1, 101)
            .Select(i => new BasketItemRequest($"item-{i}", 1))
            .ToList();
        var command = new CreateBasketCommand(items);

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.Items);
    }
}
