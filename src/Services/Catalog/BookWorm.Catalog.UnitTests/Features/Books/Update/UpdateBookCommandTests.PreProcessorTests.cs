using BookWorm.Catalog.Features.Books.Update;
using BookWorm.Catalog.Infrastructure.Blob;
using Mediator;
using Microsoft.AspNetCore.Http;

namespace BookWorm.Catalog.UnitTests.Features.Books.Update;

public sealed class UpdateBookPreProcessorTests
{
    [Test]
    public async Task GivenFormFileExists_WhenPreProcessing_ThenShouldUploadFileAndSetImageName()
    {
        // Arrange
        var formFile = new Mock<IFormFile>();
        var blobService = new Mock<IBlobService>();
        const string expectedImageUrl = "image-url.jpg";

        blobService
            .Setup(x => x.UploadFileAsync(formFile.Object, It.IsAny<CancellationToken>()))
            .ReturnsAsync(expectedImageUrl);

        var command = new UpdateBookCommand
        {
            Id = Guid.CreateVersion7(),
            Name = "Test Book",
            Description = "Description",
            Image = formFile.Object,
            Price = 10.99m,
            CategoryId = Guid.CreateVersion7(),
            PublisherId = Guid.CreateVersion7(),
            AuthorIds = [Guid.CreateVersion7()],
        };

        var handler = new UpdateBookPreProcessor(blobService.Object);

        // Act
        await handler.Handle(command, (_, _) => new(Unit.Value), CancellationToken.None);

        // Assert
        command.ImageUrn.ShouldBe(expectedImageUrl);
        blobService.Verify(
            x => x.UploadFileAsync(formFile.Object, It.IsAny<CancellationToken>()),
            Times.Once
        );
    }

    [Test]
    public async Task GivenNoFormFile_WhenPreProcessing_ThenShouldNotCallBlobService()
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
        };

        var handler = new UpdateBookPreProcessor(blobService.Object);

        // Act
        await handler.Handle(command, (_, _) => new(Unit.Value), CancellationToken.None);

        // Assert
        command.ImageUrn.ShouldBeNull();
        blobService.Verify(
            x => x.UploadFileAsync(It.IsAny<IFormFile>(), It.IsAny<CancellationToken>()),
            Times.Never
        );
    }

    [Test]
    public async Task GivenIsRemoveImageTrueWithFormFile_WhenPreProcessing_ThenShouldNotUploadFile()
    {
        // Arrange
        var formFile = new Mock<IFormFile>();
        var blobService = new Mock<IBlobService>();

        var command = new UpdateBookCommand
        {
            Id = Guid.CreateVersion7(),
            Name = "Test Book",
            Description = "Description",
            Image = formFile.Object,
            IsRemoveImage = true,
            Price = 10.99m,
            CategoryId = Guid.CreateVersion7(),
            PublisherId = Guid.CreateVersion7(),
            AuthorIds = [Guid.CreateVersion7()],
        };

        var handler = new UpdateBookPreProcessor(blobService.Object);

        // Act
        await handler.Handle(command, (_, _) => new(Unit.Value), CancellationToken.None);

        // Assert
        command.ImageUrn.ShouldBeNull();
        blobService.Verify(
            x => x.UploadFileAsync(It.IsAny<IFormFile>(), It.IsAny<CancellationToken>()),
            Times.Never
        );
    }
}
