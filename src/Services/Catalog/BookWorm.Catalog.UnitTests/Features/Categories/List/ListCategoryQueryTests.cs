using BookWorm.Catalog.Domain.AggregatesModel.CategoryAggregate;
using BookWorm.Catalog.Domain.AggregatesModel.CategoryAggregate.Specifications;
using BookWorm.Catalog.Features.Categories;
using BookWorm.Catalog.Features.Categories.List;
using Mediator;
using ZiggyCreatures.Caching.Fusion;

namespace BookWorm.Catalog.UnitTests.Features.Categories.List;

public sealed class ListCategoryQueryTests : IDisposable
{
    private readonly FusionCache _cache;
    private readonly IFixture _fixture;
    private readonly ListCategoriesHandler _handler;
    private readonly Mock<ICategoryRepository> _repositoryMock;

    public ListCategoryQueryTests()
    {
        _repositoryMock = new();
        _cache = new(new FusionCacheOptions());
        _handler = new(_repositoryMock.Object, _cache);
        _fixture = BookWormFixtureFactory.Create(new CatalogCustomization());
    }

    public void Dispose()
    {
        _cache.Dispose();
    }

    [Test]
    public void GivenListCategoriesQuery_WhenCreating_ThenShouldBeOfCorrectType()
    {
        // Act
        var query = new ListCategoriesQuery();

        // Assert
        query.ShouldNotBeNull();
        query.ShouldBeOfType<ListCategoriesQuery>();
        query.ShouldBeAssignableTo<IQuery<IReadOnlyList<CategoryDto>>>();
    }

    [Test]
    public async Task GivenValidQuery_WhenHandlingListCategories_ThenShouldReturnCategoryDtos()
    {
        // Arrange
        var categories = _fixture.CreateMany<Category>(5).ToArray();
        _repositoryMock
            .Setup(repo =>
                repo.ListAsync(It.IsAny<CategoryFilterSpec>(), It.IsAny<CancellationToken>())
            )
            .ReturnsAsync(categories);

        var query = new ListCategoriesQuery();

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.ShouldNotBeNull();
        result.Count.ShouldBe(categories.Length);
    }

    [Test]
    public async Task GivenEmptyCategories_WhenHandlingListCategories_ThenShouldReturnEmptyList()
    {
        // Arrange
        _repositoryMock
            .Setup(repo =>
                repo.ListAsync(It.IsAny<CategoryFilterSpec>(), It.IsAny<CancellationToken>())
            )
            .ReturnsAsync([]);

        var query = new ListCategoriesQuery();

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.ShouldNotBeNull();
        result.ShouldBeEmpty();
    }

    [Test]
    public async Task GivenRepositoryThrowsException_WhenHandlingListCategories_ThenShouldThrowException()
    {
        // Arrange
        _repositoryMock
            .Setup(repo =>
                repo.ListAsync(It.IsAny<CategoryFilterSpec>(), It.IsAny<CancellationToken>())
            )
            .ThrowsAsync(new("Database error"));

        var query = new ListCategoriesQuery();

        // Act & Assert
        await Should.ThrowAsync<Exception>(async () =>
            await _handler.Handle(query, CancellationToken.None)
        );
    }

    [Test]
    public void GivenTwoListCategoriesQueryInstances_WhenCompared_ThenShouldBeEqual()
    {
        // Arrange
        var query1 = new ListCategoriesQuery();
        var query2 = new ListCategoriesQuery();

        // Assert
        query1.ShouldBe(query2);
        query1.GetHashCode().ShouldBe(query2.GetHashCode());
        query1.ToString().ShouldBe(query2.ToString());
    }

    [Test]
    public void GivenTwoListCategoriesQuery_WhenComparing_ThenShouldBeEqual()
    {
        // Arrange
        var query1 = new ListCategoriesQuery();
        var query2 = new ListCategoriesQuery();

        // Act & Assert
        query1.ShouldBe(query2);
        query1.Equals(query2).ShouldBeTrue();
        (query1 == query2).ShouldBeTrue();
        (query1 != query2).ShouldBeFalse();
    }

    [Test]
    public void GivenListCategoriesQuery_WhenCallingToString_ThenShouldReturnStringRepresentation()
    {
        // Arrange
        var query = new ListCategoriesQuery();

        // Act
        var result = query.ToString();

        // Assert
        result.ShouldNotBeNull();
        result.ShouldNotBeEmpty();
        result.ShouldContain(nameof(ListCategoriesQuery));
    }

    [Test]
    public void GivenListCategoriesQuery_WhenUsingWithExpression_ThenShouldCreateIdenticalCopy()
    {
        // Arrange
        var original = new ListCategoriesQuery();

        // Act
        var copy = original with { };

        // Assert
        copy.ShouldBe(original);
        copy.ShouldNotBeSameAs(original);
    }

    [Test]
    public async Task GivenCachedCategories_WhenHandlingListCategoriesTwice_ThenShouldReturnFromCache()
    {
        // Arrange
        var categories = _fixture.CreateMany<Category>(5).ToArray();
        _repositoryMock
            .Setup(repo =>
                repo.ListAsync(It.IsAny<CategoryFilterSpec>(), It.IsAny<CancellationToken>())
            )
            .ReturnsAsync(categories);

        // Act
        var first = await _handler.Handle(new(), CancellationToken.None);
        var second = await _handler.Handle(new(), CancellationToken.None);

        // Assert
        first.Count.ShouldBe(categories.Length);
        second.Count.ShouldBe(categories.Length);
        _repositoryMock.Verify(
            repo => repo.ListAsync(It.IsAny<CategoryFilterSpec>(), It.IsAny<CancellationToken>()),
            Times.Once
        );
    }
}
