using System.Reflection;
using BookWorm.Catalog.Features.Books.Update;
using BookWorm.Chassis.Endpoints;
using Mediator;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BookWorm.Catalog.UnitTests.Features.Books.Update;

public sealed class UpdateBookEndpointTests
{
    private readonly UpdateBookEndpoint _endpoint;
    private readonly UpdateBookRequest _request;
    private readonly Mock<ISender> _senderMock;

    public UpdateBookEndpointTests()
    {
        var bookId = Guid.CreateVersion7();
        _senderMock = new();
        _endpoint = new();

        // Create a sample request with required properties
        _request = new()
        {
            Id = bookId,
            Name = "Updated Book Title",
            Description = "Updated book description",
            Price = 29.99m,
            PriceSale = 24.99m,
            CategoryId = Guid.CreateVersion7(),
            PublisherId = Guid.CreateVersion7(),
            AuthorIds = [Guid.CreateVersion7(), Guid.CreateVersion7()],
        };
    }

    [Test]
    public async Task GivenValidRequest_WhenHandleAsync_ThenShouldSendMappedCommandAndReturnNoContent()
    {
        // Arrange
        ((IHasExpectedVersion)_request).ExpectedVersion = 7;
        UpdateBookCommand? sentCommand = null;
        _senderMock
            .Setup(x => x.Send(It.IsAny<UpdateBookCommand>(), CancellationToken.None))
            .Callback<ICommand<Unit>, CancellationToken>(
                (cmd, _) => sentCommand = cmd as UpdateBookCommand
            )
            .ReturnsAsync(Unit.Value);

        // Act
        var result = await _endpoint.HandleAsync(
            _request,
            _senderMock.Object,
            CancellationToken.None
        );

        // Assert
        result.ShouldBeOfType<NoContent>();
        _senderMock.Verify(
            x => x.Send(It.IsAny<UpdateBookCommand>(), CancellationToken.None),
            Times.Once
        );
        sentCommand.ShouldNotBeNull();
        sentCommand.Id.ShouldBe(_request.Id);
        sentCommand.Name.ShouldBe(_request.Name);
        sentCommand.Description.ShouldBe(_request.Description);
        sentCommand.Price.ShouldBe(_request.Price);
        sentCommand.PriceSale.ShouldBe(_request.PriceSale);
        sentCommand.CategoryId.ShouldBe(_request.CategoryId);
        sentCommand.PublisherId.ShouldBe(_request.PublisherId);
        sentCommand.AuthorIds.ShouldBe(_request.AuthorIds);
        sentCommand.IsRemoveImage.ShouldBe(_request.IsRemoveImage);
        sentCommand.ImageUrn.ShouldBeNull();
        sentCommand.ExpectedVersion.ShouldBe(7u);
    }

    [Test]
    public async Task GivenUpdateBookRequest_WhenInspectingBindableProperties_ThenShouldNotExposeInternalProperties()
    {
        // Act
        var imageUrnProperty = typeof(UpdateBookRequest).GetProperty(
            nameof(UpdateBookCommand.ImageUrn),
            BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase
        );
        var expectedVersionProperty = typeof(UpdateBookRequest).GetProperty(
            nameof(UpdateBookCommand.ExpectedVersion),
            BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase
        );

        // Assert
        await Assert.That(imageUrnProperty).IsNull();
        await Assert.That(expectedVersionProperty).IsNull();
        await Assert
            .That(typeof(IHasExpectedVersion).IsAssignableFrom(typeof(UpdateBookRequest)))
            .IsTrue();
    }
}
