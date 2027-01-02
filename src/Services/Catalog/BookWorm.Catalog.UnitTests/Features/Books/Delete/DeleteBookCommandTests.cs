using BookWorm.Catalog.Domain.AggregatesModel.BookAggregate;
using BookWorm.Catalog.Features.Books.Delete;
using BookWorm.Chassis.Exceptions;
using Mediator;

namespace BookWorm.Catalog.UnitTests.Features.Books.Delete;

internal sealed class DeleteBookCommandTests
{
    [Test]
    [CatalogAutoDataSource]
    internal async Task GivenExistingBookId_WhenHandlingDeleteBookCommand_ThenShouldDeleteBookAndSaveChanges(
        [Frozen] Mock<IBookRepository> repositoryMock,
        DeleteBookHandler handler,
        Book book
    )
    {
        // Arrange
        var command = new DeleteBookCommand((Guid)book.Id);

        repositoryMock
            .Setup(r =>
                r.GetByIdForUpdateAsync((Guid)book.Id, false, It.IsAny<CancellationToken>())
            )
            .ReturnsAsync(book);

        repositoryMock
            .Setup(r => r.UnitOfWork.SaveEntitiesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.ShouldBe(Unit.Value);
        repositoryMock.Verify(
            r => r.GetByIdForUpdateAsync((Guid)book.Id, false, It.IsAny<CancellationToken>()),
            Times.Once
        );
        repositoryMock.Verify(
            r => r.UnitOfWork.SaveEntitiesAsync(It.IsAny<CancellationToken>()),
            Times.Once
        );
    }

    [Test]
    [CatalogAutoDataSource]
    internal async Task GivenNonExistingBookId_WhenHandlingDeleteBookCommand_ThenShouldThrowNotFoundException(
        [Frozen] Mock<IBookRepository> repositoryMock,
        DeleteBookHandler handler,
        Guid bookId
    )
    {
        // Arrange
        var command = new DeleteBookCommand(bookId);

        repositoryMock
            .Setup(r => r.GetByIdForUpdateAsync(bookId, false, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Book)null!);

        // Act & Assert
        var exception = await Should.ThrowAsync<NotFoundException>(async () =>
            await handler.Handle(command, CancellationToken.None)
        );

        exception.Message.ShouldContain(bookId.ToString());
        repositoryMock.Verify(
            r => r.GetByIdForUpdateAsync(bookId, false, It.IsAny<CancellationToken>()),
            Times.Once
        );
        repositoryMock.Verify(
            r => r.UnitOfWork.SaveEntitiesAsync(It.IsAny<CancellationToken>()),
            Times.Never
        );
    }
}
