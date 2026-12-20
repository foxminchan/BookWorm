using BookWorm.Catalog.Domain.AggregatesModel.AuthorAggregate;
using BookWorm.Catalog.Domain.AggregatesModel.AuthorAggregate.Specifications;
using BookWorm.Chassis.Data.Specification;
using BookWorm.Chassis.Data.Specification.Evaluators;
using BookWorm.Constants.Core;

namespace BookWorm.Catalog.UnitTests.Domain;

public sealed class AuthorFilterSpecTests
{
    [Test]
    public void GivenDefaultParameters_WhenCreatingSpec_ThenShouldOrderByNameThenIdWithDefaultLimit()
    {
        // Act
        var spec = new AuthorFilterSpec();

        // Assert
        spec.AsNoTracking.ShouldBeTrue();
        spec.Take.ShouldBe(Pagination.DefaultQueryLimit);
        var orderExpressions = spec.OrderExpressions.ToArray();
        orderExpressions.Length.ShouldBe(2);
        orderExpressions[0].OrderType.ShouldBe(OrderType.OrderBy);
        orderExpressions[1].OrderType.ShouldBe(OrderType.ThenBy);
    }

    [Test]
    public void GivenMoreAuthorsThanLimit_WhenEvaluatingSpec_ThenShouldReturnOrderedLimitedAuthors()
    {
        // Arrange
        Author[] authors = [new("Charlie"), new("Alice"), new("Bob")];
        var spec = new AuthorFilterSpec(2);

        // Act
        var result = SpecificationEvaluator
            .Instance.GetQuery(authors.AsQueryable(), spec)
            .ToArray();

        // Assert
        result.Select(a => a.Name).ShouldBe(["Alice", "Bob"]);
    }
}
