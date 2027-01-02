using BookWorm.Catalog.Domain.AggregatesModel.AuthorAggregate;
using BookWorm.Catalog.Features.Authors.Update;
using BookWorm.Chassis.Exceptions;

namespace BookWorm.Catalog.UnitTests.Features.Authors.Update;

internal sealed class UpdateAuthorCommandTests
{
    [Test]
    [CatalogAutoDataSource]
    internal async Task GivenValidCommand_WhenHandlingUpdateAuthor_ThenShouldUpdateAuthorName(
        [Frozen] Mock<IAuthorRepository> repositoryMock,
        UpdateAuthorHandler handler,
        Author author
    )
    {
        // Arrange
        var command = new UpdateAuthorCommand(author.Id, "New Author Name");

        repositoryMock
            .Setup(r => r.GetByIdAsync((Guid)author.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(author);

        repositoryMock
            .Setup(r => r.UnitOfWork.SaveEntitiesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        // Act
        await handler.Handle(command, CancellationToken.None);

        // Assert
        author.Name.ShouldBe("New Author Name");
        repositoryMock.Verify(
            r => r.UnitOfWork.SaveEntitiesAsync(It.IsAny<CancellationToken>()),
            Times.Once
        );
    }

    [Test]
    [CatalogAutoDataSource]
    internal async Task GivenInvalidAuthorId_WhenHandlingUpdateAuthor_ThenShouldThrowNotFoundException(
        [Frozen] Mock<IAuthorRepository> repositoryMock,
        UpdateAuthorHandler handler,
        AuthorId authorId
    )
    {
        // Arrange
        var command = new UpdateAuthorCommand(authorId, "New Author Name");

        repositoryMock
            .Setup(r => r.GetByIdAsync((Guid)command.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Author)null!);

        // Act & Assert
        await Should.ThrowAsync<NotFoundException>(async () =>
            await handler.Handle(command, CancellationToken.None)
        );
    }
}
