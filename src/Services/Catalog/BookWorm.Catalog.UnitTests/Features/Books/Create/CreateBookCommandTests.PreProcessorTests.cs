using BookWorm.Catalog.Domain.AggregatesModel.BookAggregate;
using BookWorm.Catalog.Features.Books.Create;
using BookWorm.Catalog.Infrastructure.Blob;
using Mediator;
using Microsoft.AspNetCore.Http;

namespace BookWorm.Catalog.UnitTests.Features.Books.Create;

public sealed class CreateBookPreProcessorTests
{
    [Test]
    public async Task GivenValidImageFile_WhenProcessing_ThenShouldUploadFileAndSetImageName()
    {
        // Arrange
        const string imageName = "an-image.jpg";
        var mockBlobService = new Mock<IBlobService>();
        mockBlobService
            .Setup(s => s.UploadFileAsync(It.IsAny<IFormFile>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(imageName);

        var mockFile = new Mock<IFormFile>();
        var command = new CreateBookCommand
        {
            Name = "Test Book",
            Description = "Test Description",
            Image = mockFile.Object,
            Price = 29.99m,
            PriceSale = 19.99m,
            CategoryId = Guid.CreateVersion7(),
            PublisherId = Guid.CreateVersion7(),
            AuthorIds = [Guid.CreateVersion7()],
        };

        var handler = new CreateBookPreProcessor(mockBlobService.Object);

        // Act
        await handler.Handle(
            command,
            (_, _) => new(BookId.From(Guid.CreateVersion7())),
            CancellationToken.None
        );

        // Assert
        command.ImageName.ShouldBe(imageName);
        mockBlobService.Verify(
            s => s.UploadFileAsync(mockFile.Object, It.IsAny<CancellationToken>()),
            Times.Once
        );
    }

    [Test]
    public async Task GivenNullImage_WhenProcessing_ThenShouldNotCallBlobService()
    {
        // Arrange
        var mockBlobService = new Mock<IBlobService>();
        var command = new CreateBookCommand
        {
            Name = "Test Book",
            Description = "Test Description",
            Price = 29.99m,
            PriceSale = 19.99m,
            CategoryId = Guid.CreateVersion7(),
            PublisherId = Guid.CreateVersion7(),
            AuthorIds = [Guid.CreateVersion7()],
        };

        var handler = new CreateBookPreProcessor(mockBlobService.Object);

        // Act
        await handler.Handle(
            command,
            (_, _) => new(BookId.From(Guid.CreateVersion7())),
            CancellationToken.None
        );

        // Assert
        command.ImageName.ShouldBeNull();
        mockBlobService.Verify(
            s => s.UploadFileAsync(It.IsAny<IFormFile>(), It.IsAny<CancellationToken>()),
            Times.Never
        );
    }

    [Test]
    public async Task GivenCreateBookPreProcessor_WhenInspectingInterfaces_ThenShouldImplementPipelineBehaviorForBookId()
    {
        await Assert
            .That(
                typeof(IPipelineBehavior<CreateBookCommand, BookId>).IsAssignableFrom(
                    typeof(CreateBookPreProcessor)
                )
            )
            .IsTrue();
    }
}
