using BookWorm.Catalog.Domain.AggregatesModel.BookAggregate;
using BookWorm.Catalog.Domain.AggregatesModel.BookAggregate.Specifications;
using BookWorm.Catalog.Features.Books;
using BookWorm.Catalog.Features.Books.Similar;
using BookWorm.Catalog.UnitTests.Fakers;
using BookWorm.Chassis.AI.Search;
using BookWorm.Chassis.Data.Mapper;
using BookWorm.Chassis.Exceptions;
using ZiggyCreatures.Caching.Fusion;

namespace BookWorm.Catalog.UnitTests.Features.Books.Similar;

public sealed class GetSimilarBooksQueryTests
{
    private List<Book> _books = null!;
    private FusionCache _cache = null!;
    private GetSimilarBooksHandler _handler = null!;
    private Mock<ISearch> _mockSearch = null!;
    private Mock<IAsyncMapper<CachedBook, BookDto>> _mockMapper = null!;
    private Mock<IBookRepository> _mockRepository = null!;

    [Before(Test)]
    public void Setup()
    {
        _mockSearch = new();
        _mockRepository = new();
        _mockMapper = new();
        _cache = new(new FusionCacheOptions());
        _handler = new(_mockSearch.Object, _mockRepository.Object, _cache, _mockMapper.Object);

        _books = new BookFaker().Generate(5);
    }

    [After(Test)]
    public void Teardown()
    {
        _cache.Dispose();
    }

    private static BookDto ToDto(Book b) =>
        new(
            b.Id,
            b.Name,
            b.Description,
            b.Image,
            b.Price.OriginalPrice,
            b.Price.DiscountPrice,
            b.Status,
            null,
            null,
            [],
            b.AverageRating,
            b.TotalReviews
        );

    [Test]
    public async Task GivenNonExistentBookId_WhenHandlingGetSimilarBooksQuery_ThenShouldThrowNotFoundException()
    {
        // Arrange
        var bookId = BookId.From(Guid.CreateVersion7());
        _mockRepository
            .Setup(r => r.GetByIdAsync((Guid)bookId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Book?)null);

        // Act
        var act = async () =>
            await _handler.Handle(new GetSimilarBooksQuery(bookId), CancellationToken.None);

        // Assert
        await act.ShouldThrowAsync<NotFoundException>();
        _mockSearch.Verify(
            s =>
                s.SearchAsync(
                    It.IsAny<string>(),
                    It.IsAny<ICollection<string>>(),
                    It.IsAny<int>(),
                    It.IsAny<CancellationToken>()
                ),
            Times.Never
        );
    }

    [Test]
    public async Task GivenValidBook_WhenHandlingGetSimilarBooksQuery_ThenShouldExcludeSelfAndPreserveRankOrder()
    {
        // Arrange
        var source = _books[0];
        var similarA = _books[2];
        var similarB = _books[1];
        var limit = 2;

        _mockRepository
            .Setup(r => r.GetByIdAsync((Guid)source.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(source);

        _mockSearch
            .Setup(s =>
                s.SearchAsync(
                    It.IsAny<string>(),
                    It.IsAny<ICollection<string>>(),
                    limit + 1,
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync([
                new TextSnippet { Id = (Guid)source.Id, Content = "self" },
                new TextSnippet { Id = (Guid)similarA.Id, Content = "a" },
                new TextSnippet { Id = (Guid)similarB.Id, Content = "b" },
            ]);

        // Return in reversed order from DB to verify rank ordering is preserved.
        _mockRepository
            .Setup(r => r.ListAsync(It.IsAny<BookFilterSpec>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([similarB, similarA]);

        _mockMapper
            .Setup(m =>
                m.MapAsync(It.IsAny<IReadOnlyList<CachedBook>>(), It.IsAny<CancellationToken>())
            )
            .ReturnsAsync(
                (IReadOnlyList<CachedBook> items, CancellationToken _) =>
                    [.. items.Select(i => ToDto(_books.First(b => b.Id == i.Id)))]
            );

        // Act
        var result = await _handler.Handle(
            new GetSimilarBooksQuery(source.Id, limit),
            CancellationToken.None
        );

        // Assert
        result.Count.ShouldBe(2);
        result[0].Id.ShouldBe(similarA.Id);
        result[1].Id.ShouldBe(similarB.Id);
    }

    [Test]
    public async Task GivenOnlySelfReturnedBySearch_WhenHandlingGetSimilarBooksQuery_ThenShouldReturnEmptyList()
    {
        // Arrange
        var source = _books[0];
        _mockRepository
            .Setup(r => r.GetByIdAsync((Guid)source.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(source);

        _mockSearch
            .Setup(s =>
                s.SearchAsync(
                    It.IsAny<string>(),
                    It.IsAny<ICollection<string>>(),
                    It.IsAny<int>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync([new TextSnippet { Id = (Guid)source.Id, Content = "self" }]);

        // Act
        var result = await _handler.Handle(
            new GetSimilarBooksQuery(source.Id),
            CancellationToken.None
        );

        // Assert
        result.ShouldBeEmpty();
        _mockRepository.Verify(
            r => r.ListAsync(It.IsAny<BookFilterSpec>(), It.IsAny<CancellationToken>()),
            Times.Never
        );
    }

    [Test]
    public async Task GivenRepeatedQuery_WhenHandlingGetSimilarBooksQuery_ThenShouldReturnFromCache()
    {
        // Arrange
        var source = _books[0];
        var similar = _books[1];
        var query = new GetSimilarBooksQuery(source.Id);

        _mockRepository
            .Setup(r => r.GetByIdAsync((Guid)source.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(source);

        _mockSearch
            .Setup(s =>
                s.SearchAsync(
                    It.IsAny<string>(),
                    It.IsAny<ICollection<string>>(),
                    It.IsAny<int>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync([new TextSnippet { Id = (Guid)similar.Id, Content = "similar" }]);

        _mockRepository
            .Setup(r => r.ListAsync(It.IsAny<BookFilterSpec>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([similar]);

        _mockMapper
            .Setup(m =>
                m.MapAsync(It.IsAny<IReadOnlyList<CachedBook>>(), It.IsAny<CancellationToken>())
            )
            .ReturnsAsync([ToDto(similar)]);

        // Act
        var first = await _handler.Handle(query, CancellationToken.None);
        var second = await _handler.Handle(query, CancellationToken.None);

        // Assert
        first.Count.ShouldBe(1);
        second.Count.ShouldBe(1);
        _mockSearch.Verify(
            s =>
                s.SearchAsync(
                    It.IsAny<string>(),
                    It.IsAny<ICollection<string>>(),
                    It.IsAny<int>(),
                    It.IsAny<CancellationToken>()
                ),
            Times.Once
        );
        _mockRepository.Verify(
            r => r.ListAsync(It.IsAny<BookFilterSpec>(), It.IsAny<CancellationToken>()),
            Times.Once
        );
    }
}
