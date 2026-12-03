using BookWorm.Catalog.Features.Books.Update;
using BookWorm.Catalog.Infrastructure.Blob;
using Mediator;

namespace BookWorm.Catalog.UnitTests.Features.Books.Update;

public sealed class UpdateBookPostProcessorTests
{
    [Test]
    public async Task GivenOldImageUrnExists_WhenProcessing_ThenShouldDeleteOldFileAndKeepNewImageUrn()
    {
        // Arrange
        var blobService = new Mock<IBlobService>();
        const string oldImageName = "old-image-to-delete.jpg";
        const string newImageName = "new-image-to-keep.jpg";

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
            ImageUrn = newImageName,
            OldImageUrn = oldImageName,
        };

        var handler = new UpdateBookPostProcessor(blobService.Object);

        // Act
        await handler.Handle(command, (_, _) => new(Unit.Value), CancellationToken.None);

        // Assert
        blobService.Verify(
            x => x.DeleteFileAsync(oldImageName, It.IsAny<CancellationToken>()),
            Times.Once
        );
        blobService.Verify(
            x => x.DeleteFileAsync(newImageName, It.IsAny<CancellationToken>()),
            Times.Never
        );
    }

    [Test]
    public async Task GivenOldImageUrnIsNull_WhenProcessing_ThenShouldNotCallBlobService()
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
    public async Task GivenIsRemoveImageTrueButNoOldImageUrn_WhenProcessing_ThenShouldNotCallBlobService()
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
}
