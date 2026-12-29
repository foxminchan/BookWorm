using BookWorm.Ordering.WebHooks.Domain.AggregatesModel.SubscriptionAggregate;
using BookWorm.Ordering.WebHooks.Features.Subscriptions.Update;
using BookWorm.Ordering.WebHooks.Infrastructure.Delivery;
using BookWorm.Ordering.WebHooks.Infrastructure.Delivery.Validation;
using FluentValidation.TestHelper;

namespace BookWorm.Ordering.WebHooks.UnitTests.Features.Subscriptions.Update;

public sealed class UpdateSubscriptionValidatorTests
{
    private readonly Mock<IWebhookUrlValidator> _urlValidatorMock = new();
    private readonly UpdateSubscriptionValidator _validator;

    public UpdateSubscriptionValidatorTests()
    {
        _urlValidatorMock
            .Setup(x =>
                x.ValidateAsync("https://partner.example.com/hook", It.IsAny<CancellationToken>())
            )
            .ReturnsAsync(WebhookUrlValidationResult.Success());
        _urlValidatorMock
            .Setup(x => x.ValidateAsync("http://localhost/hook", It.IsAny<CancellationToken>()))
            .ReturnsAsync(WebhookUrlValidationResult.Failure("HTTPS required."));

        _validator = new(_urlValidatorMock.Object);
    }

    [Test]
    public async Task GivenValidCommand_WhenValidating_ThenShouldNotHaveErrors()
    {
        // Arrange
        var command = new UpdateSubscriptionCommand(
            Guid.CreateVersion7(),
            "Partner ERP",
            "https://partner.example.com/hook",
            [WebhookEventTypes.OrderPlaced],
            true
        );

        // Act
        var result = await _validator.TestValidateAsync(command);

        // Assert
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Test]
    public async Task GivenInvalidCommand_WhenValidating_ThenShouldHaveErrorsForEachField()
    {
        // Arrange
        var command = new UpdateSubscriptionCommand(
            Guid.Empty,
            "",
            "http://localhost/hook",
            ["order.unknown"],
            false
        );

        // Act
        var result = await _validator.TestValidateAsync(command);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.Id);
        result.ShouldHaveValidationErrorFor(x => x.Name);
        result.ShouldHaveValidationErrorFor(x => x.TargetUrl);
        result.ShouldHaveValidationErrorFor(x => x.EventTypes);
    }
}
