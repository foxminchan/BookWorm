using System.Reflection;
using BookWorm.Catalog.Domain.AggregatesModel.BookAggregate;
using BookWorm.Catalog.Features.Books.Create;
using Mediator;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;

namespace BookWorm.Catalog.UnitTests.Features.Books.Create;

public sealed class CreateBookEndpointTests
{
    private readonly CreateBookEndpoint _endpoint;
    private readonly BookId _expectedId;
    private readonly LinkGenerator _linkGenerator;
    private readonly CreateBookRequest _request;
    private readonly Mock<ISender> _senderMock;

    public CreateBookEndpointTests()
    {
        _senderMock = new();
        _endpoint = new();
        _expectedId = BookId.From(Guid.CreateVersion7());
        _linkGenerator = new Mock<LinkGenerator>().Object;

        // Create a mock IFormFile for the image
        var imageMock = new Mock<IFormFile>();

        // Create a valid request with test data
        _request = new()
        {
            Name = "Test Book",
            Description = "Test Description",
            Image = imageMock.Object,
            Price = 19.99m,
            CategoryId = Guid.CreateVersion7(),
            PublisherId = Guid.CreateVersion7(),
            AuthorIds = [Guid.CreateVersion7()],
        };
    }

    [Test]
    public async Task GivenValidRequest_WhenHandlingCreateBook_ThenShouldCallSenderWithMappedCommandAndNullImageName()
    {
        // Arrange
        CreateBookCommand? sentCommand = null;
        _senderMock
            .Setup(s => s.Send(It.IsAny<CreateBookCommand>(), It.IsAny<CancellationToken>()))
            .Callback<ICommand<BookId>, CancellationToken>(
                (cmd, _) => sentCommand = cmd as CreateBookCommand
            )
            .ReturnsAsync(_expectedId);

        // Act
        await _endpoint.HandleAsync(_request, _senderMock.Object, _linkGenerator);

        // Assert
        _senderMock.Verify(
            s => s.Send(It.IsAny<CreateBookCommand>(), It.IsAny<CancellationToken>()),
            Times.Once
        );
        sentCommand.ShouldNotBeNull();
        sentCommand.Name.ShouldBe(_request.Name);
        sentCommand.Description.ShouldBe(_request.Description);
        sentCommand.Image.ShouldBe(_request.Image);
        sentCommand.Price.ShouldBe(_request.Price);
        sentCommand.PriceSale.ShouldBe(_request.PriceSale);
        sentCommand.CategoryId.ShouldBe(_request.CategoryId);
        sentCommand.PublisherId.ShouldBe(_request.PublisherId);
        sentCommand.AuthorIds.ShouldBe(_request.AuthorIds);
        sentCommand.ImageName.ShouldBeNull();
    }

    [Test]
    public async Task GivenValidRequest_WhenHandlingCreateBook_ThenShouldReturnCreatedWithExpectedId()
    {
        // Arrange
        _senderMock
            .Setup(s => s.Send(It.IsAny<CreateBookCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(_expectedId);

        // Act
        var result = await _endpoint.HandleAsync(_request, _senderMock.Object, _linkGenerator);

        // Assert
        result.ShouldBeOfType<Created<BookId>>();
        result.Value.ShouldBe(_expectedId);
    }

    [Test]
    public async Task GivenExceptionFromSender_WhenHandlingCreateBook_ThenShouldPropagateException()
    {
        // Arrange
        var expectedException = new InvalidOperationException("Test exception");
        _senderMock
            .Setup(s => s.Send(It.IsAny<CreateBookCommand>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(expectedException);

        // Act
        var act = async () =>
            await _endpoint.HandleAsync(_request, _senderMock.Object, _linkGenerator);

        // Assert
        var exception = await act.ShouldThrowAsync<InvalidOperationException>();
        exception.Message.ShouldBe(expectedException.Message);
    }

    [Test]
    public async Task GivenCreateBookRequest_WhenInspectingBindableProperties_ThenShouldNotExposeImageName()
    {
        // Act
        var imageNameProperty = typeof(CreateBookRequest).GetProperty(
            nameof(CreateBookCommand.ImageName),
            BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase
        );

        // Assert
        await Assert.That(imageNameProperty).IsNull();
    }
}
