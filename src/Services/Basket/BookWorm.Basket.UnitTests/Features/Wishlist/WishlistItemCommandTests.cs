using System.Security.Claims;
using BookWorm.Basket.Domain;
using BookWorm.Basket.Features.Wishlist.AddItem;
using BookWorm.Basket.Features.Wishlist.RemoveItem;
using BookWorm.Basket.Grpc.Services.Book;
using BookWorm.Catalog.Grpc.Services;
using BookWorm.Chassis.Exceptions;
using Grpc.Core;
using Mediator;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BookWorm.Basket.UnitTests.Features.Wishlist;

public sealed class WishlistItemCommandTests
{
    private static readonly DateTimeOffset _now = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
    private Guid _bookId;

    private Mock<IBookService> _bookServiceMock = null!;
    private Mock<ClaimsPrincipal> _claimsPrincipalMock = null!;
    private Mock<IWishlistRepository> _repositoryMock = null!;
    private Mock<TimeProvider> _timeProviderMock = null!;
    private string _userId = null!;

    [Before(Test)]
    public void Setup()
    {
        _userId = Guid.CreateVersion7().ToString();
        _bookId = Guid.CreateVersion7();
        _repositoryMock = new();
        _bookServiceMock = new();
        _timeProviderMock = new();
        _timeProviderMock.Setup(x => x.GetUtcNow()).Returns(_now);
        _claimsPrincipalMock = new();
        _claimsPrincipalMock
            .Setup(x => x.FindFirst(ClaimTypes.NameIdentifier))
            .Returns(new Claim(ClaimTypes.NameIdentifier, _userId));
        _repositoryMock
            .Setup(x => x.SaveWishlistAsync(It.IsAny<CustomerWishlist>()))
            .ReturnsAsync(true);
    }

    private AddWishlistItemHandler CreateAddHandler()
    {
        return new(
            _repositoryMock.Object,
            _bookServiceMock.Object,
            _claimsPrincipalMock.Object,
            _timeProviderMock.Object
        );
    }

    [Test]
    public async Task GivenNoWishlistAndExistingBook_WhenAdding_ThenShouldCreateWishlistWithBook()
    {
        // Arrange
        _repositoryMock
            .Setup(x => x.GetWishlistAsync(_userId))
            .ReturnsAsync((CustomerWishlist?)null);
        _bookServiceMock
            .Setup(x => x.GetBookByIdAsync(_bookId.ToString(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new GetBookResponse { Id = _bookId.ToString() });

        // Act
        await CreateAddHandler().Handle(new(_bookId), CancellationToken.None);

        // Assert
        _repositoryMock.Verify(
            x =>
                x.SaveWishlistAsync(
                    It.Is<CustomerWishlist>(w =>
                        (string)w.Id == _userId
                        && w.Items.Count == 1
                        && w.Items.First().BookId == _bookId.ToString()
                        && w.Items.First().AddedAt == _now.UtcDateTime
                    )
                ),
            Times.Once
        );
    }

    [Test]
    public async Task GivenBookAlreadySaved_WhenAdding_ThenShouldSkipLookupAndSave()
    {
        // Arrange
        _repositoryMock
            .Setup(x => x.GetWishlistAsync(_userId))
            .ReturnsAsync(
                CustomerWishlist.Rehydrate(_userId, [new(_bookId.ToString(), _now.UtcDateTime)])
            );

        // Act
        var result = await CreateAddHandler().Handle(new(_bookId), CancellationToken.None);

        // Assert
        result.ShouldBe(Unit.Value);
        _bookServiceMock.Verify(
            x => x.GetBookByIdAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never
        );
        _repositoryMock.Verify(x => x.SaveWishlistAsync(It.IsAny<CustomerWishlist>()), Times.Never);
    }

    [Test]
    public async Task GivenUnknownBook_WhenAdding_ThenShouldThrowNotFound()
    {
        // Arrange
        _repositoryMock
            .Setup(x => x.GetWishlistAsync(_userId))
            .ReturnsAsync((CustomerWishlist?)null);
        _bookServiceMock
            .Setup(x => x.GetBookByIdAsync(_bookId.ToString(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new RpcException(new(StatusCode.NotFound, "not found")));

        // Act & Assert
        var exception = await Should.ThrowAsync<NotFoundException>(async () =>
            await CreateAddHandler().Handle(new(_bookId), CancellationToken.None)
        );
        exception.Message.ShouldBe($"Book with id {_bookId} not found.");
        _repositoryMock.Verify(x => x.SaveWishlistAsync(It.IsAny<CustomerWishlist>()), Times.Never);
    }

    [Test]
    public async Task GivenBookLookupReturnsNull_WhenAdding_ThenShouldThrowNotFound()
    {
        // Arrange
        _repositoryMock
            .Setup(x => x.GetWishlistAsync(_userId))
            .ReturnsAsync((CustomerWishlist?)null);
        _bookServiceMock
            .Setup(x => x.GetBookByIdAsync(_bookId.ToString(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((GetBookResponse?)null);

        // Act & Assert
        var exception = await Should.ThrowAsync<NotFoundException>(async () =>
            await CreateAddHandler().Handle(new(_bookId), CancellationToken.None)
        );
        exception.Message.ShouldBe($"Book with id {_bookId} not found.");
        _repositoryMock.Verify(x => x.SaveWishlistAsync(It.IsAny<CustomerWishlist>()), Times.Never);
    }

    [Test]
    public async Task GivenSaveFails_WhenRemoving_ThenShouldThrow()
    {
        // Arrange
        _repositoryMock
            .Setup(x => x.GetWishlistAsync(_userId))
            .ReturnsAsync(
                CustomerWishlist.Rehydrate(_userId, [new(_bookId.ToString(), _now.UtcDateTime)])
            );
        _repositoryMock
            .Setup(x => x.SaveWishlistAsync(It.IsAny<CustomerWishlist>()))
            .ReturnsAsync(false);
        var handler = new RemoveWishlistItemHandler(
            _repositoryMock.Object,
            _claimsPrincipalMock.Object
        );

        // Act & Assert
        await Should.ThrowAsync<BasketCreatedException>(async () =>
            await handler.Handle(new(_bookId), CancellationToken.None)
        );
    }

    [Test]
    public async Task GivenSaveFails_WhenAdding_ThenShouldThrow()
    {
        // Arrange
        _repositoryMock
            .Setup(x => x.GetWishlistAsync(_userId))
            .ReturnsAsync((CustomerWishlist?)null);
        _bookServiceMock
            .Setup(x => x.GetBookByIdAsync(_bookId.ToString(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new GetBookResponse { Id = _bookId.ToString() });
        _repositoryMock
            .Setup(x => x.SaveWishlistAsync(It.IsAny<CustomerWishlist>()))
            .ReturnsAsync(false);

        // Act & Assert
        await Should.ThrowAsync<BasketCreatedException>(async () =>
            await CreateAddHandler().Handle(new(_bookId), CancellationToken.None)
        );
    }

    [Test]
    public async Task GivenSavedBook_WhenRemoving_ThenShouldSaveWishlistWithoutBook()
    {
        // Arrange
        _repositoryMock
            .Setup(x => x.GetWishlistAsync(_userId))
            .ReturnsAsync(
                CustomerWishlist.Rehydrate(_userId, [new(_bookId.ToString(), _now.UtcDateTime)])
            );
        var handler = new RemoveWishlistItemHandler(
            _repositoryMock.Object,
            _claimsPrincipalMock.Object
        );

        // Act
        await handler.Handle(new(_bookId), CancellationToken.None);

        // Assert
        _repositoryMock.Verify(
            x => x.SaveWishlistAsync(It.Is<CustomerWishlist>(w => w.Items.Count == 0)),
            Times.Once
        );
    }

    [Test]
    public async Task GivenBookNotInWishlist_WhenRemoving_ThenShouldThrowNotFound()
    {
        // Arrange
        _repositoryMock
            .Setup(x => x.GetWishlistAsync(_userId))
            .ReturnsAsync((CustomerWishlist?)null);
        var handler = new RemoveWishlistItemHandler(
            _repositoryMock.Object,
            _claimsPrincipalMock.Object
        );

        // Act & Assert
        await Should.ThrowAsync<NotFoundException>(async () =>
            await handler.Handle(new(_bookId), CancellationToken.None)
        );
        _repositoryMock.Verify(x => x.SaveWishlistAsync(It.IsAny<CustomerWishlist>()), Times.Never);
    }

    [Test]
    public async Task GivenBookId_WhenCallingAddEndpoint_ThenShouldSendCommandAndReturnNoContent()
    {
        // Arrange
        var senderMock = new Mock<ISender>();
        senderMock
            .Setup(x => x.Send(It.IsAny<AddWishlistItemCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Unit.Value);

        // Act
        var result = await new AddWishlistItemEndpoint().HandleAsync(_bookId, senderMock.Object);

        // Assert
        result.ShouldBeOfType<NoContent>();
        senderMock.Verify(
            x => x.Send(new AddWishlistItemCommand(_bookId), It.IsAny<CancellationToken>()),
            Times.Once
        );
    }

    [Test]
    public async Task GivenBookId_WhenCallingRemoveEndpoint_ThenShouldSendCommandAndReturnNoContent()
    {
        // Arrange
        var senderMock = new Mock<ISender>();
        senderMock
            .Setup(x =>
                x.Send(It.IsAny<RemoveWishlistItemCommand>(), It.IsAny<CancellationToken>())
            )
            .ReturnsAsync(Unit.Value);

        // Act
        var result = await new RemoveWishlistItemEndpoint().HandleAsync(_bookId, senderMock.Object);

        // Assert
        result.ShouldBeOfType<NoContent>();
        senderMock.Verify(
            x => x.Send(new RemoveWishlistItemCommand(_bookId), It.IsAny<CancellationToken>()),
            Times.Once
        );
    }
}
