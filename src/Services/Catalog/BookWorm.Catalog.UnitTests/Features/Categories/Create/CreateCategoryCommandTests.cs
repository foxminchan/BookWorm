using BookWorm.Catalog.Domain.AggregatesModel.CategoryAggregate;
using BookWorm.Catalog.Features.Categories.Create;

namespace BookWorm.Catalog.UnitTests.Features.Categories.Create;

internal sealed class CreateCategoryCommandTests
{
    [Test]
    [CatalogAutoDataSource]
    internal async Task GivenValidCommand_WhenHandlingCreateCategory_ThenShouldCallSaveEntitiesAsync(
        [Frozen] Mock<ICategoryRepository> repositoryMock,
        CreateCategoryHandler handler,
        CreateCategoryCommand command,
        CategoryId categoryId
    )
    {
        // Arrange
        var category = new Category(command.Name) { Id = categoryId };

        repositoryMock
            .Setup(r => r.AddAsync(It.IsAny<Category>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(category);
        repositoryMock
            .Setup(r => r.UnitOfWork.SaveEntitiesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.ShouldBe((Guid)categoryId);
        repositoryMock.Verify(
            r =>
                r.AddAsync(
                    It.Is<Category>(c => c.Name == command.Name),
                    It.IsAny<CancellationToken>()
                ),
            Times.Once
        );
        repositoryMock.Verify(
            r => r.UnitOfWork.SaveEntitiesAsync(It.IsAny<CancellationToken>()),
            Times.Once
        );
    }

    [Test]
    [CatalogAutoDataSource]
    internal async Task GivenRepositoryThrowsException_WhenHandlingCreateCategory_ThenShouldThrowException(
        [Frozen] Mock<ICategoryRepository> repositoryMock,
        CreateCategoryHandler handler,
        CreateCategoryCommand command
    )
    {
        // Arrange
        repositoryMock
            .Setup(r => r.AddAsync(It.IsAny<Category>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new("Database error"));

        // Act & Assert
        await Should.ThrowAsync<Exception>(async () =>
            await handler.Handle(command, CancellationToken.None)
        );
    }
}
