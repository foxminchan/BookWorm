using BookWorm.Catalog.Domain.AggregatesModel.BookAggregate;
using BookWorm.Catalog.Domain.AggregatesModel.CategoryAggregate;
using BookWorm.Catalog.Domain.AggregatesModel.PublisherAggregate;
using BookWorm.Catalog.Features.Books.Update;
using BookWorm.Catalog.Infrastructure.Blob;
using BookWorm.Catalog.UnitTests.Fakers;
using Mediator;

namespace BookWorm.Catalog.UnitTests.Features.Books.Update;

public sealed class UpdateBookPostProcessorTests
{
    [Test]
    public async Task GivenIsRemoveImageTrueAndImageNameExists_WhenProcessing_ThenShouldDeleteFile()
    {
        // Arrange
        var blobService = new Mock<IBlobService>();
        const string imageName = "image-to-delete.jpg";

        var command = new UpdateBookCommand
        {
            Id = Guid.CreateVersion7(),
            Name = "Test Book",
            Description = "Description",
            Price = 10.99m,
            CategoryId = Guid.CreateVersion7(),
            PublisherId = Guid.CreateVersion7(),
            AuthorIds = [Guid.CreateVersion7()],
            IsRemoveImage = true,
            ImageUrn = imageName,
        };

        var handler = new UpdateBookPostProcessor(blobService.Object);

        // Act
        await handler.Handle(command, (_, _) => new(Unit.Value), CancellationToken.None);

        // Assert
        blobService.Verify(
            x => x.DeleteFileAsync(imageName, It.IsAny<CancellationToken>()),
            Times.Once
        );
    }

    [Test]
    public async Task GivenIsRemoveImageFalse_WhenProcessing_ThenShouldNotCallBlobService()
    {
        // Arrange
        var blobService = new Mock<IBlobService>();
        const string imageName = "image.jpg";

        var command = new UpdateBookCommand
        {
            Id = Guid.CreateVersion7(),
            Name = "Test Book",
            Description = "Description",
            Price = 10.99m,
            CategoryId = Guid.CreateVersion7(),
            PublisherId = Guid.CreateVersion7(),
            AuthorIds = [Guid.CreateVersion7()],
            ImageUrn = imageName,
        };

        var handler = new UpdateBookPostProcessor(blobService.Object);

        // Act
        await handler.Handle(command, (_, _) => new(Unit.Value), CancellationToken.None);

        // Assert
        blobService.Verify(
            x => x.DeleteFileAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never
        );
    }

    [Test]
    public async Task GivenIsRemoveImageTrueButNoImageName_WhenProcessing_ThenShouldNotCallBlobService()
    {
        // Arrange
        var blobService = new Mock<IBlobService>();

        var command = new UpdateBookCommand
        {
            Id = Guid.CreateVersion7(),
            Name = "Test Book",
            Description = "Description",
            Price = 10.99m,
            CategoryId = Guid.CreateVersion7(),
            PublisherId = Guid.CreateVersion7(),
            AuthorIds = [Guid.CreateVersion7()],
            IsRemoveImage = true,
        };

        var handler = new UpdateBookPostProcessor(blobService.Object);

        // Act
        await handler.Handle(command, (_, _) => new(Unit.Value), CancellationToken.None);

        // Assert
        blobService.Verify(
            x => x.DeleteFileAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never
        );
    }

    [Test]
    public async Task GivenUpdateHandlerAndPostProcessor_WhenIsRemoveImageTrueWithForgedImageUrn_ThenShouldDeleteOnlyDatabaseImage()
    {
        // Arrange
        var book = new BookFaker().Generate(1)[0];
        book.Update(
            book.Name!,
            book.Description,
            book.Price?.OriginalPrice ?? 0,
            book.Price?.DiscountPrice,
            "db-image-urn.jpg",
            CategoryId.From((Guid)(CategoryId)book.CategoryId!),
            PublisherId.From((Guid)(PublisherId)book.PublisherId!),
            [.. book.BookAuthors.Select(x => x.AuthorId)]
        );

        var repository = new Mock<IBookRepository>();
        repository
            .Setup(x => x.GetByIdAsync((Guid)book.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(book);
        repository
            .Setup(x => x.UnitOfWork.SaveEntitiesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var blobService = new Mock<IBlobService>();
        var handler = new UpdateBookHandler(repository.Object);
        var postProcessor = new UpdateBookPostProcessor(blobService.Object);

        var command = new UpdateBookCommand
        {
            Id = (Guid)book.Id,
            Name = book.Name!,
            Description = book.Description!,
            Price = book.Price?.OriginalPrice ?? 0,
            PriceSale = book.Price?.DiscountPrice,
            CategoryId = (Guid)(CategoryId)book.CategoryId!,
            PublisherId = (Guid)(PublisherId)book.PublisherId!,
            AuthorIds = [.. book.BookAuthors.Select(x => (Guid)x.AuthorId)],
            IsRemoveImage = true,
            ImageUrn = "attacker-arbitrary-blob.jpg",
        };

        // Act
        await postProcessor.Handle(
            command,
            (msg, ct) => handler.Handle(msg, ct),
            CancellationToken.None
        );

        // Assert
        blobService.Verify(
            x => x.DeleteFileAsync("db-image-urn.jpg", It.IsAny<CancellationToken>()),
            Times.Once
        );
        blobService.Verify(
            x => x.DeleteFileAsync("attacker-arbitrary-blob.jpg", It.IsAny<CancellationToken>()),
            Times.Never
        );
    }
}
