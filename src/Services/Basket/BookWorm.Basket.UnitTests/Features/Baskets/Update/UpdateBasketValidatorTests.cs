using BookWorm.Basket.Features.Baskets.Update;
using FluentValidation.TestHelper;

namespace BookWorm.Basket.UnitTests.Features.Baskets.Update;

public sealed class UpdateBasketValidatorTests
{
    private readonly UpdateBasketValidator _validator = new();

    [Test]
    public void GivenValidItems_WhenValidating_ThenShouldNotHaveValidationErrors()
    {
        // Arrange
        var command = new UpdateBasketCommand([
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
        var command = new UpdateBasketCommand([]);

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.Items);
    }

    [Test]
    public void GivenNullItemsList_WhenValidating_ThenShouldHaveValidationError()
    {
        // Arrange
        var command = new UpdateBasketCommand(null!);

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.Items);
    }

    [Test]
    public void GivenItemWithEmptyId_WhenValidating_ThenShouldHaveValidationError()
    {
        // Arrange
        var command = new UpdateBasketCommand([new(string.Empty, 1)]);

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
        var command = new UpdateBasketCommand([new("item1", invalidQuantity)]);

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldHaveValidationErrorFor("Items[0].Quantity");
    }
}
