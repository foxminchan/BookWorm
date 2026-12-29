using BookWorm.Ordering.WebHooks.Features.Subscriptions.RotateSecret;
using FluentValidation.TestHelper;

namespace BookWorm.Ordering.WebHooks.UnitTests.Features.Subscriptions.RotateSecret;

public sealed class RotateSecretValidatorTests
{
    private readonly RotateSecretValidator _validator = new();

    [Test]
    [Arguments(null)]
    [Arguments(0)]
    [Arguments(24)]
    [Arguments(168)]
    public void GivenValidCommand_WhenValidating_ThenShouldNotHaveErrors(int? gracePeriodHours)
    {
        // Arrange
        var command = new RotateSecretCommand(Guid.CreateVersion7(), gracePeriodHours);

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Test]
    public void GivenEmptyId_WhenValidating_ThenShouldHaveError()
    {
        // Arrange
        var command = new RotateSecretCommand(Guid.Empty, 24);

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.Id);
    }

    [Test]
    [Arguments(-1)]
    [Arguments(169)]
    public void GivenInvalidGracePeriod_WhenValidating_ThenShouldHaveError(int gracePeriodHours)
    {
        // Arrange
        var command = new RotateSecretCommand(Guid.CreateVersion7(), gracePeriodHours);

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.GracePeriodHours);
    }
}
