using System.Reflection;
using BookWorm.Catalog.Domain.AggregatesModel.BookAggregate;
using BookWorm.Catalog.Domain.AggregatesModel.CategoryAggregate;
using BookWorm.Catalog.Domain.AggregatesModel.PublisherAggregate;
using BookWorm.Catalog.Features.Books.Create;
using BookWorm.Catalog.Infrastructure.Blob;
using BookWorm.SharedKernel.SeedWork;
using Microsoft.Extensions.Logging;

namespace BookWorm.Catalog.UnitTests.Features.Books.Create;

public sealed class CreateBookCommandTests
{
    [Test]
    public async Task GivenValidCommand_WhenHandling_ThenShouldCreateBookCorrectly()
    {
        // Arrange
        var command = BookWormFixtureFactory
            .Create(new CatalogCustomization())
            .Create<CreateBookCommand>();
        command.ImageName = "test-image.jpg"; // Set image name as if pre-processor ran

        var bookId = Guid.CreateVersion7();

        var mockRepo = new Mock<IBookRepository>();
        mockRepo
            .Setup(r => r.AddAsync(It.IsAny<Book>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                (Book b, CancellationToken _) =>
                {
                    typeof(Entity<BookId>)
                        .GetProperty(
                            nameof(Entity<>.Id),
                            BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly
                        )!
                        .SetValue(b, BookId.From(bookId));
                    return b;
                }
            );

        mockRepo
            .Setup(r => r.UnitOfWork.SaveEntitiesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var handler = new CreateBookHandler(mockRepo.Object);

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.ShouldBe(BookId.From(bookId));
        mockRepo.Verify(
            r =>
                r.AddAsync(
                    It.Is<Book>(b =>
                        b.Name == command.Name
                        && b.Description == command.Description
                        && b.Image == command.ImageName
                        && b.Price.OriginalPrice == command.Price
                        && b.Price.DiscountPrice == command.PriceSale
                        && (Guid)(CategoryId)b.CategoryId! == command.CategoryId
                        && (Guid)(PublisherId)b.PublisherId! == command.PublisherId
                    ),
                    It.IsAny<CancellationToken>()
                ),
            Times.Once
        );

        mockRepo.Verify(
            r => r.UnitOfWork.SaveEntitiesAsync(It.IsAny<CancellationToken>()),
            Times.Once
        );
    }

    [Test]
    public async Task GivenValidCommand_WhenHandling_ThenShouldCreateBookWithCorrectAuthors()
    {
        // Arrange
        var command = BookWormFixtureFactory
            .Create(new CatalogCustomization())
            .Create<CreateBookCommand>();
        Book? capturedBook = null;

        var mockRepo = new Mock<IBookRepository>();
        mockRepo
            .Setup(r => r.AddAsync(It.IsAny<Book>(), It.IsAny<CancellationToken>()))
            .Callback<Book, CancellationToken>((book, _) => capturedBook = book)
            .ReturnsAsync(
                (Book b, CancellationToken _) =>
                {
                    typeof(Entity<BookId>)
                        .GetProperty(
                            nameof(Entity<>.Id),
                            BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly
                        )!
                        .SetValue(b, BookId.From(Guid.CreateVersion7()));
                    return b;
                }
            );

        mockRepo
            .Setup(r => r.UnitOfWork.SaveEntitiesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var handler = new CreateBookHandler(mockRepo.Object);

        // Act
        await handler.Handle(command, CancellationToken.None);

        // Assert
        capturedBook.ShouldNotBeNull();
        capturedBook?.BookAuthors.Count.ShouldBe(command.AuthorIds.Length);

        foreach (var authorId in command.AuthorIds)
        {
            capturedBook?.BookAuthors.ShouldContain(ba => (Guid)ba.AuthorId == authorId);
        }
    }

    [Test]
    public async Task GivenCommandWithImage_WhenRepositoryThrows_ThenShouldDeleteImageAndRethrow()
    {
        // Arrange
        var command = BookWormFixtureFactory
            .Create(new CatalogCustomization())
            .Create<CreateBookCommand>();
        command.ImageName = "orphaned-image.jpg";

        var mockRepo = new Mock<IBookRepository>();
        mockRepo
            .Setup(r => r.AddAsync(It.IsAny<Book>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Database error"));

        var mockBlobService = new Mock<IBlobService>();
        mockBlobService
            .Setup(b => b.DeleteFileAsync("orphaned-image.jpg", CancellationToken.None))
            .Returns(Task.CompletedTask);

        var handler = new CreateBookHandler(mockRepo.Object, mockBlobService.Object);

        // Act
        var act = () => handler.Handle(command, CancellationToken.None).AsTask();

        // Assert
        await act.ShouldThrowAsync<InvalidOperationException>();
        mockBlobService.Verify(
            b => b.DeleteFileAsync("orphaned-image.jpg", CancellationToken.None),
            Times.Once
        );
    }

    [Test]
    public async Task GivenCommandWithoutImage_WhenRepositoryThrows_ThenShouldNotDeleteImageAndRethrow()
    {
        // Arrange
        var command = BookWormFixtureFactory
            .Create(new CatalogCustomization())
            .Create<CreateBookCommand>();
        command.ImageName = null;

        var mockRepo = new Mock<IBookRepository>();
        mockRepo
            .Setup(r => r.AddAsync(It.IsAny<Book>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Database error"));

        var mockBlobService = new Mock<IBlobService>();
        var handler = new CreateBookHandler(mockRepo.Object, mockBlobService.Object);

        // Act
        var act = () => handler.Handle(command, CancellationToken.None).AsTask();

        // Assert
        await act.ShouldThrowAsync<InvalidOperationException>();
        mockBlobService.Verify(
            b => b.DeleteFileAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never
        );
    }

    [Test]
    public async Task GivenCommandWithImageAndNoBlobService_WhenRepositoryThrows_ThenShouldRethrow()
    {
        // Arrange
        var command = BookWormFixtureFactory
            .Create(new CatalogCustomization())
            .Create<CreateBookCommand>();
        command.ImageName = "orphaned-image.jpg";

        var mockRepo = new Mock<IBookRepository>();
        mockRepo
            .Setup(r => r.AddAsync(It.IsAny<Book>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Database error"));

        var handler = new CreateBookHandler(mockRepo.Object);

        // Act
        var act = () => handler.Handle(command, CancellationToken.None).AsTask();

        // Assert
        await act.ShouldThrowAsync<InvalidOperationException>();
    }

    [Test]
    public async Task GivenCommandWithImage_WhenRepositoryAndCleanupThrow_ThenShouldLogErrorAndRethrowOriginal()
    {
        // Arrange
        var command = BookWormFixtureFactory
            .Create(new CatalogCustomization())
            .Create<CreateBookCommand>();
        command.ImageName = "orphaned-image.jpg";

        var mockRepo = new Mock<IBookRepository>();
        mockRepo
            .Setup(r => r.AddAsync(It.IsAny<Book>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Database error"));

        var mockBlobService = new Mock<IBlobService>();
        mockBlobService
            .Setup(b => b.DeleteFileAsync("orphaned-image.jpg", CancellationToken.None))
            .ThrowsAsync(new IOException("Blob cleanup error"));

        var mockLogger = new Mock<ILogger<CreateBookHandler>>();
        var handler = new CreateBookHandler(
            mockRepo.Object,
            mockBlobService.Object,
            mockLogger.Object
        );

        // Act
        var act = () => handler.Handle(command, CancellationToken.None).AsTask();

        // Assert
        var ex = await act.ShouldThrowAsync<InvalidOperationException>();
        ex.Message.ShouldBe("Database error");
        mockLogger.Verify(
            x =>
                x.Log(
                    LogLevel.Error,
                    It.IsAny<EventId>(),
                    It.IsAny<It.IsAnyType>(),
                    It.IsAny<IOException>(),
                    It.IsAny<Func<It.IsAnyType, Exception?, string>>()
                ),
            Times.Once
        );
    }
}
