using BookWorm.Catalog.Domain.AggregatesModel.AuthorAggregate;
using BookWorm.Catalog.Features.Authors.Create;

namespace BookWorm.Catalog.UnitTests.Features.Authors.Create;

internal sealed class CreateAuthorCommandTests
{
    [Test]
    [CatalogAutoDataSource]
    internal async Task GivenValidCommand_WhenHandlingCreateAuthor_ThenShouldCallSaveEntitiesAsync(
        [Frozen] Mock<IAuthorRepository> repositoryMock,
        CreateAuthorHandler handler,
        CreateAuthorCommand command,
        Author author
    )
    {
        // Arrange
        repositoryMock
            .Setup(r => r.AddAsync(It.IsAny<Author>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(author);
        repositoryMock
            .Setup(r => r.UnitOfWork.SaveEntitiesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.ShouldBe(author.Id);
        repositoryMock.Verify(
            r =>
                r.AddAsync(
                    It.Is<Author>(a => a.Name == command.Name),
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
    internal async Task GivenRepositoryThrowsException_WhenHandlingCreateAuthor_ThenShouldThrowException(
        [Frozen] Mock<IAuthorRepository> repositoryMock,
        CreateAuthorHandler handler,
        CreateAuthorCommand command
    )
    {
        // Arrange
        repositoryMock
            .Setup(r => r.AddAsync(It.IsAny<Author>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new("Repository error"));

        // Act & Assert
        await Should.ThrowAsync<Exception>(async () =>
            await handler.Handle(command, CancellationToken.None)
        );
        repositoryMock.Verify(
            r =>
                r.AddAsync(
                    It.Is<Author>(a => a.Name == command.Name),
                    It.IsAny<CancellationToken>()
                ),
            Times.Once
        );
        repositoryMock.Verify(
            r => r.UnitOfWork.SaveEntitiesAsync(It.IsAny<CancellationToken>()),
            Times.Never
        );
    }
}
