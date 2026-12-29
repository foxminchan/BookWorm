using BookWorm.Constants.Core;
using BookWorm.Ordering.WebHooks.Features.Deliveries.List;
using FluentValidation.TestHelper;

namespace BookWorm.Ordering.WebHooks.UnitTests.Features.Deliveries.List;

public sealed class ListDeliveriesValidatorTests
{
    private readonly ListDeliveriesValidator _validator = new();

    [Test]
    public void GivenValidQuery_WhenValidating_ThenShouldNotHaveErrors()
    {
        // Arrange
        var query = new ListDeliveriesQuery(Guid.CreateVersion7(), null, 1, 10);

        // Act
        var result = _validator.TestValidate(query);

        // Assert
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Test]
    public void GivenEmptySubscriptionId_WhenValidating_ThenShouldHaveError()
    {
        // Arrange
        var query = new ListDeliveriesQuery(Guid.Empty);

        // Act
        var result = _validator.TestValidate(query);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.SubscriptionId);
    }

    [Test]
    [Arguments(0)]
    [Arguments(-1)]
    public void GivenInvalidPageIndex_WhenValidating_ThenShouldHaveError(int pageIndex)
    {
        // Arrange
        var query = new ListDeliveriesQuery(Guid.CreateVersion7(), null, pageIndex, 10);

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
        var query = new ListDeliveriesQuery(Guid.CreateVersion7(), null, 1, pageSize);

        // Act
        var result = _validator.TestValidate(query);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.PageSize);
    }
}
