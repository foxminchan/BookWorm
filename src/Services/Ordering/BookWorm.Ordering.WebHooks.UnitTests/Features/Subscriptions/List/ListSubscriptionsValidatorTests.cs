using BookWorm.Constants.Core;
using BookWorm.Ordering.WebHooks.Features.Subscriptions.List;
using FluentValidation.TestHelper;

namespace BookWorm.Ordering.WebHooks.UnitTests.Features.Subscriptions.List;

public sealed class ListSubscriptionsValidatorTests
{
    private readonly ListSubscriptionsValidator _validator = new();

    [Test]
    public void GivenValidQuery_WhenValidating_ThenShouldNotHaveErrors()
    {
        // Arrange
        var query = new ListSubscriptionsQuery(1, 10);

        // Act
        var result = _validator.TestValidate(query);

        // Assert
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Test]
    [Arguments(0)]
    [Arguments(-1)]
    public void GivenInvalidPageIndex_WhenValidating_ThenShouldHaveError(int pageIndex)
    {
        // Arrange
        var query = new ListSubscriptionsQuery(pageIndex, 10);

        // Act
        var result = _validator.TestValidate(query);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.PageIndex);
    }

    [Test]
    [Arguments(0)]
    [Arguments(Pagination.DefaultQueryLimit + 1)]
    public void GivenInvalidPageSize_WhenValidating_ThenShouldHaveError(int pageSize)
    {
        // Arrange
        var query = new ListSubscriptionsQuery(1, pageSize);

        // Act
        var result = _validator.TestValidate(query);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.PageSize);
    }
}
