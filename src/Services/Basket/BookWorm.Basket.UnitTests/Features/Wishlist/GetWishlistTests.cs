using System.Security.Claims;
using BookWorm.Basket.Domain.AggregatesModel.WishlistAggregate;
using BookWorm.Basket.Domain.ValueObjects;
using BookWorm.Basket.Features.Wishlist;
using BookWorm.Basket.Features.Wishlist.Get;
using BookWorm.Basket.Grpc.Services.Book;
using BookWorm.Catalog.Grpc.Services;
using Mediator;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BookWorm.Basket.UnitTests.Features.Wishlist;

public sealed class GetWishlistTests
{
    private static readonly DateTime _now = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    private Mock<ClaimsPrincipal> _claimsPrincipalMock = null!;
    private Mock<IWishlistRepository> _repositoryMock = null!;
    private string _userId = null!;

    [Before(Test)]
    public void Setup()
    {
        _userId = Guid.CreateVersion7().ToString();
        _repositoryMock = new();
        _claimsPrincipalMock = new();
        _claimsPrincipalMock
            .Setup(x => x.FindFirst(ClaimTypes.NameIdentifier))
            .Returns(new Claim(ClaimTypes.NameIdentifier, _userId));
    }

    [Test]
    public async Task GivenNoWishlist_WhenHandlingQuery_ThenShouldReturnEmptyWishlist()
    {
        // Arrange
        _repositoryMock
            .Setup(x => x.GetWishlistAsync(_userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((CustomerWishlist?)null);
        var handler = new GetWishlistHandler(_repositoryMock.Object, _claimsPrincipalMock.Object);

        // Act
        var result = await handler.Handle(new(), CancellationToken.None);

        // Assert
        result.Items.ShouldBeEmpty();
    }

    [Test]
    public async Task GivenWishlistWithItems_WhenHandlingQuery_ThenShouldReturnNewestFirst()
    {
        // Arrange
        var older = Guid.CreateVersion7();
        var newer = Guid.CreateVersion7();
        _repositoryMock
            .Setup(x => x.GetWishlistAsync(_userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                CustomerWishlist.Rehydrate(
                    _userId,
                    [new(BookId.From(older), _now), new(BookId.From(newer), _now.AddHours(1))]
                )
            );
        var handler = new GetWishlistHandler(_repositoryMock.Object, _claimsPrincipalMock.Object);

        // Act
        var result = await handler.Handle(new(), CancellationToken.None);

        // Assert
        result.Items.Select(i => i.Id).ShouldBe([newer.ToString("D"), older.ToString("D")]);
    }

    [Test]
    public async Task GivenUnauthenticatedUser_WhenHandlingQuery_ThenShouldThrowUnauthorized()
    {
        // Arrange
        _claimsPrincipalMock
            .Setup(x => x.FindFirst(ClaimTypes.NameIdentifier))
            .Returns((Claim?)null);
        var handler = new GetWishlistHandler(_repositoryMock.Object, _claimsPrincipalMock.Object);

        // Act & Assert
        await Should.ThrowAsync<UnauthorizedAccessException>(async () =>
            await handler.Handle(new(), CancellationToken.None)
        );
        _repositoryMock.Verify(
            x => x.GetWishlistAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never
        );
    }

    [Test]
    public async Task GivenWishlistItems_WhenPostProcessing_ThenShouldEnrichWithBookDetails()
    {
        // Arrange
        var knownId = Guid.CreateVersion7().ToString();
        var unknownId = Guid.CreateVersion7().ToString();
        var dto = new WishlistDto([new(knownId, _now), new(unknownId, _now)]);
        var bookServiceMock = new Mock<IBookService>();
        bookServiceMock
            .Setup(x =>
                x.GetBooksByIdsAsync(It.IsAny<IEnumerable<string>>(), It.IsAny<CancellationToken>())
            )
            .ReturnsAsync(
                new GetBooksResponse
                {
                    Books =
                    {
                        new GetBookResponse
                        {
                            Id = knownId,
                            Name = "Domain-Driven Design",
                            Price = 49.99m,
                            PriceSale = 39.99m,
                        },
                    },
                }
            );
        var processor = new GetWishlistPostProcessor(bookServiceMock.Object);

        // Act
        var result = await processor.Handle(new(), (_, _) => new(dto), CancellationToken.None);

        // Assert
        result.Items[0].Name.ShouldBe("Domain-Driven Design");
        result.Items[0].Price.ShouldBe(49.99m);
        result.Items[0].PriceSale.ShouldBe(39.99m);
        result.Items[1].Name.ShouldBeNull();
    }

    [Test]
    public async Task GivenEmptyWishlist_WhenPostProcessing_ThenShouldNotCallBookService()
    {
        // Arrange
        var bookServiceMock = new Mock<IBookService>();
        var processor = new GetWishlistPostProcessor(bookServiceMock.Object);
        var empty = new WishlistDto([]);

        // Act
        var result = await processor.Handle(new(), (_, _) => new(empty), CancellationToken.None);

        // Assert
        result.ShouldBe(empty);
        bookServiceMock.Verify(
            x =>
                x.GetBooksByIdsAsync(
                    It.IsAny<IEnumerable<string>>(),
                    It.IsAny<CancellationToken>()
                ),
            Times.Never
        );
    }

    [Test]
    public async Task GivenRequest_WhenCallingEndpoint_ThenShouldReturnOkWithWishlist()
    {
        // Arrange
        var expected = new WishlistDto([new(Guid.CreateVersion7().ToString(), _now)]);
        var senderMock = new Mock<ISender>();
        senderMock
            .Setup(x => x.Send(It.IsAny<GetWishlistQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(expected);

        // Act
        var result = await new GetWishlistEndpoint().HandleAsync(senderMock.Object);

        // Assert
        result.ShouldBeOfType<Ok<WishlistDto>>();
        result.Value.ShouldBe(expected);
    }
}
