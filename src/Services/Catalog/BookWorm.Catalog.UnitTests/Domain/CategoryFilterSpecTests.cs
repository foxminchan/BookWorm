using BookWorm.Catalog.Domain.AggregatesModel.CategoryAggregate;
using BookWorm.Catalog.Domain.AggregatesModel.CategoryAggregate.Specifications;
using BookWorm.Chassis.Data.Specification;
using BookWorm.Chassis.Data.Specification.Evaluators;
using BookWorm.Constants.Core;

namespace BookWorm.Catalog.UnitTests.Domain;

public sealed class CategoryFilterSpecTests
{
    [Test]
    public void GivenDefaultParameters_WhenCreatingSpec_ThenShouldOrderByNameThenIdWithDefaultLimit()
    {
        // Act
        var spec = new CategoryFilterSpec();

        // Assert
        spec.AsNoTracking.ShouldBeTrue();
        spec.Take.ShouldBe(Pagination.DefaultQueryLimit);
        var orderExpressions = spec.OrderExpressions.ToArray();
        orderExpressions.Length.ShouldBe(2);
        orderExpressions[0].OrderType.ShouldBe(OrderType.OrderBy);
        orderExpressions[1].OrderType.ShouldBe(OrderType.ThenBy);
    }

    [Test]
    public void GivenMoreCategoriesThanLimit_WhenEvaluatingSpec_ThenShouldReturnOrderedLimitedCategories()
    {
        // Arrange
        Category[] categories = [new("Fiction"), new("Art"), new("Biography")];
        var spec = new CategoryFilterSpec(2);

        // Act
        var result = SpecificationEvaluator
            .Instance.GetQuery(categories.AsQueryable(), spec)
            .ToArray();

        // Assert
        result.Select(c => c.Name).ShouldBe(["Art", "Biography"]);
    }
}
