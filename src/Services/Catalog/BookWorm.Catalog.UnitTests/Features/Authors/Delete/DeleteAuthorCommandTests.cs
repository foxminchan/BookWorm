using BookWorm.Catalog.Domain.AggregatesModel.AuthorAggregate;
using BookWorm.Catalog.Domain.Events;
using BookWorm.Catalog.Features.Authors.Delete;
using BookWorm.Chassis.Exceptions;
using Mediator;

namespace BookWorm.Catalog.UnitTests.Features.Authors.Delete;

internal sealed class DeleteAuthorCommandTests
{
    [Test]
    [CatalogAutoDataSource]
    internal async Task GivenValidCommand_WhenHandlingDeleteAuthor_ThenShouldCallDeleteAndSaveEntitiesAsync(
        [Frozen] Mock<IAuthorRepository> repositoryMock,
        DeleteAuthorHandler handler,
        Author author
    )
    {
        // Arrange
        var command = new DeleteAuthorCommand(author.Id);

        repositoryMock
            .Setup(r => r.GetByIdAsync((Guid)author.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(author);

        repositoryMock.Setup(r => r.Delete(author));

        repositoryMock
            .Setup(r => r.UnitOfWork.SaveEntitiesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.ShouldBe(Unit.Value);
        author.DomainEvents.ShouldContain(e => e is AuthorDeletedEvent);
        repositoryMock.Verify(r => r.Delete(author), Times.Once);
        repositoryMock.Verify(
            r => r.UnitOfWork.SaveEntitiesAsync(It.IsAny<CancellationToken>()),
            Times.Once
        );
    }

    [Test]
    [CatalogAutoDataSource]
    internal async Task GivenInvalidCommand_WhenHandlingDeleteAuthor_ThenShouldThrowNotFoundException(
        [Frozen] Mock<IAuthorRepository> repositoryMock,
        DeleteAuthorHandler handler,
        AuthorId authorId
    )
    {
        // Arrange
        var command = new DeleteAuthorCommand(authorId);

        repositoryMock
            .Setup(r => r.GetByIdAsync((Guid)command.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Author)null!);

        // Act
        var act = async () => await handler.Handle(command, CancellationToken.None);

        // Assert
        await act.ShouldThrowAsync<NotFoundException>();
        repositoryMock.Verify(r => r.Delete(It.IsAny<Author>()), Times.Never);
        repositoryMock.Verify(
            r => r.UnitOfWork.SaveEntitiesAsync(It.IsAny<CancellationToken>()),
            Times.Never
        );
    }
}
