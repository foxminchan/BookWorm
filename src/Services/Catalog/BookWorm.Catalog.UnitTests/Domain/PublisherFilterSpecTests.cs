using BookWorm.Catalog.Domain.AggregatesModel.PublisherAggregate;
using BookWorm.Catalog.Domain.AggregatesModel.PublisherAggregate.Specifications;
using BookWorm.Chassis.Data.Specification;
using BookWorm.Chassis.Data.Specification.Evaluators;
using BookWorm.Constants.Core;

namespace BookWorm.Catalog.UnitTests.Domain;

public sealed class PublisherFilterSpecTests
{
    [Test]
    public void GivenDefaultParameters_WhenCreatingSpec_ThenShouldOrderByNameThenIdWithDefaultLimit()
    {
        // Act
        var spec = new PublisherFilterSpec();

        // Assert
        spec.AsNoTracking.ShouldBeTrue();
        spec.Take.ShouldBe(Pagination.DefaultQueryLimit);
        var orderExpressions = spec.OrderExpressions.ToArray();
        orderExpressions.Length.ShouldBe(2);
        orderExpressions[0].OrderType.ShouldBe(OrderType.OrderBy);
        orderExpressions[1].OrderType.ShouldBe(OrderType.ThenBy);
    }

    [Test]
    public void GivenMorePublishersThanLimit_WhenEvaluatingSpec_ThenShouldReturnOrderedLimitedPublishers()
    {
        // Arrange
        Publisher[] publishers = [new("Penguin"), new("Apress"), new("Manning")];
        var spec = new PublisherFilterSpec(2);

        // Act
        var result = SpecificationEvaluator
            .Instance.GetQuery(publishers.AsQueryable(), spec)
            .ToArray();

        // Assert
        result.Select(p => p.Name).ShouldBe(["Apress", "Manning"]);
    }
}
