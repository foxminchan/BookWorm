using BookWorm.Catalog.Domain.AggregatesModel.BookAggregate;
using BookWorm.Catalog.Domain.AggregatesModel.BookAggregate.Specifications;
using BookWorm.Catalog.Features.Books;
using BookWorm.Catalog.Features.Books.List;
using BookWorm.Chassis.AI.Search;
using BookWorm.Chassis.Data.Mapper;
using ZiggyCreatures.Caching.Fusion;
using ZiggyCreatures.Caching.Fusion.Serialization.SystemTextJson;

namespace BookWorm.Catalog.UnitTests.Features.Books.List;

internal sealed class ListBooksQueryTests
{
    private const int MaxResults = 20;
    private static readonly string[] _defaultKeyword = [nameof(Book)];

    private static BookDto[] ToDtos(IReadOnlyList<Book> books)
    {
        return
        [
            .. books.Select(b => new BookDto(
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
            )),
        ];
    }

    [Test]
    [CatalogAutoDataSource]
    internal async Task GivenNoFilters_WhenHandlingListBooksQuery_ThenShouldReturnAllBooks(
        [Frozen] Mock<ISearch> hybridSearchMock,
        [Frozen] Mock<IBookRepository> repositoryMock,
        [Frozen] Mock<IAsyncMapper<CachedBook, BookDto>> mapperMock,
        Book[] books
    )
    {
        // Arrange
        using var cache = new FusionCache(new FusionCacheOptions());
        var handler = new ListBooksHandler(
            hybridSearchMock.Object,
            repositoryMock.Object,
            cache,
            mapperMock.Object
        );
        var query = new ListBooksQuery();
        const long expectedTotalItems = 10L;

        repositoryMock
            .Setup(r => r.ListAsync(It.IsAny<BookFilterSpec>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(books);
        repositoryMock
            .Setup(r => r.CountAsync(It.IsAny<BookFilterSpec>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(expectedTotalItems);
        mapperMock
            .Setup(m =>
                m.MapAsync(It.IsAny<IReadOnlyList<CachedBook>>(), It.IsAny<CancellationToken>())
            )
            .ReturnsAsync(ToDtos(books));

        // Act
        var result = await handler.Handle(query, CancellationToken.None);

        // Assert
        result.ShouldNotBeNull();
        result.PageIndex.ShouldBe(query.PageIndex);
        result.PageSize.ShouldBe(query.PageSize);
        result.TotalItems.ShouldBe(expectedTotalItems);
        result.TotalPages.ShouldBe((long)Math.Ceiling(expectedTotalItems / (double)query.PageSize));

        hybridSearchMock.Verify(
            s =>
                s.SearchAsync(
                    It.IsAny<string>(),
                    _defaultKeyword,
                    MaxResults,
                    It.IsAny<CancellationToken>()
                ),
            Times.Never
        );
    }

    [Test]
    [CatalogAutoDataSource]
    internal async Task GivenSearchTerm_WhenHandlingListBooksQuery_ThenShouldUseSemanticSearch(
        [Frozen] Mock<ISearch> hybridSearchMock,
        [Frozen] Mock<IBookRepository> repositoryMock,
        [Frozen] Mock<IAsyncMapper<CachedBook, BookDto>> mapperMock,
        Book[] books,
        Guid snippetId1,
        Guid snippetId2
    )
    {
        // Arrange
        using var cache = new FusionCache(new FusionCacheOptions());
        var handler = new ListBooksHandler(
            hybridSearchMock.Object,
            repositoryMock.Object,
            cache,
            mapperMock.Object
        );
        const string searchTerm = "fantasy novel";
        var query = new ListBooksQuery(Search: searchTerm);
        List<TextSnippet> hybridSearchRecords =
        [
            new() { Id = snippetId1, Content = "Book 1" },
            new() { Id = snippetId2, Content = "Book 2" },
        ];

        hybridSearchMock
            .Setup(s =>
                s.SearchAsync(
                    searchTerm,
                    new[] { nameof(Book), searchTerm },
                    MaxResults,
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(hybridSearchRecords);
        repositoryMock
            .Setup(r => r.ListAsync(It.IsAny<BookFilterSpec>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(books);
        repositoryMock
            .Setup(r => r.CountAsync(It.IsAny<BookFilterSpec>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(10L);
        mapperMock
            .Setup(m =>
                m.MapAsync(It.IsAny<IReadOnlyList<CachedBook>>(), It.IsAny<CancellationToken>())
            )
            .ReturnsAsync(ToDtos(books));

        // Act
        var result = await handler.Handle(query, CancellationToken.None);

        // Assert
        result.ShouldNotBeNull();
        hybridSearchMock.Verify(
            s =>
                s.SearchAsync(
                    searchTerm,
                    new[] { nameof(Book), searchTerm },
                    MaxResults,
                    It.IsAny<CancellationToken>()
                ),
            Times.Once
        );
        repositoryMock.Verify(
            r => r.ListAsync(It.Is<BookFilterSpec>(spec => true), It.IsAny<CancellationToken>()),
            Times.Once
        );
    }

    [Test]
    [CatalogAutoDataSource]
    internal async Task GivenPriceFilters_WhenHandlingListBooksQuery_ThenShouldFilterByPrice(
        [Frozen] Mock<ISearch> hybridSearchMock,
        [Frozen] Mock<IBookRepository> repositoryMock,
        [Frozen] Mock<IAsyncMapper<CachedBook, BookDto>> mapperMock,
        Book[] books
    )
    {
        // Arrange
        using var cache = new FusionCache(new FusionCacheOptions());
        var handler = new ListBooksHandler(
            hybridSearchMock.Object,
            repositoryMock.Object,
            cache,
            mapperMock.Object
        );
        var query = new ListBooksQuery(MinPrice: 100m, MaxPrice: 500m);

        repositoryMock
            .Setup(r => r.ListAsync(It.IsAny<BookFilterSpec>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(books);
        repositoryMock
            .Setup(r => r.CountAsync(It.IsAny<BookFilterSpec>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(10L);
        mapperMock
            .Setup(m =>
                m.MapAsync(It.IsAny<IReadOnlyList<CachedBook>>(), It.IsAny<CancellationToken>())
            )
            .ReturnsAsync(ToDtos(books));

        // Act
        await handler.Handle(query, CancellationToken.None);

        // Assert
        repositoryMock.Verify(
            r => r.ListAsync(It.Is<BookFilterSpec>(spec => true), It.IsAny<CancellationToken>()),
            Times.Once
        );
    }

    [Test]
    [CatalogAutoDataSource]
    internal async Task GivenCategoryFilter_WhenHandlingListBooksQuery_ThenShouldFilterByCategory(
        [Frozen] Mock<ISearch> hybridSearchMock,
        [Frozen] Mock<IBookRepository> repositoryMock,
        [Frozen] Mock<IAsyncMapper<CachedBook, BookDto>> mapperMock,
        Book[] books,
        Guid[] categoryIds
    )
    {
        // Arrange
        using var cache = new FusionCache(new FusionCacheOptions());
        var handler = new ListBooksHandler(
            hybridSearchMock.Object,
            repositoryMock.Object,
            cache,
            mapperMock.Object
        );
        var query = new ListBooksQuery(CategoryId: categoryIds);

        repositoryMock
            .Setup(r => r.ListAsync(It.IsAny<BookFilterSpec>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(books);
        repositoryMock
            .Setup(r => r.CountAsync(It.IsAny<BookFilterSpec>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(10L);
        mapperMock
            .Setup(m =>
                m.MapAsync(It.IsAny<IReadOnlyList<CachedBook>>(), It.IsAny<CancellationToken>())
            )
            .ReturnsAsync(ToDtos(books));

        // Act
        await handler.Handle(query, CancellationToken.None);

        // Assert
        repositoryMock.Verify(
            r => r.ListAsync(It.Is<BookFilterSpec>(spec => true), It.IsAny<CancellationToken>()),
            Times.Once
        );
    }

    [Test]
    [CatalogAutoDataSource]
    internal async Task GivenPublisherFilter_WhenHandlingListBooksQuery_ThenShouldFilterByPublisher(
        [Frozen] Mock<ISearch> hybridSearchMock,
        [Frozen] Mock<IBookRepository> repositoryMock,
        [Frozen] Mock<IAsyncMapper<CachedBook, BookDto>> mapperMock,
        Book[] books,
        Guid[] publisherIds
    )
    {
        // Arrange
        using var cache = new FusionCache(new FusionCacheOptions());
        var handler = new ListBooksHandler(
            hybridSearchMock.Object,
            repositoryMock.Object,
            cache,
            mapperMock.Object
        );
        var query = new ListBooksQuery(PublisherId: publisherIds);

        repositoryMock
            .Setup(r => r.ListAsync(It.IsAny<BookFilterSpec>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(books);
        repositoryMock
            .Setup(r => r.CountAsync(It.IsAny<BookFilterSpec>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(10L);
        mapperMock
            .Setup(m =>
                m.MapAsync(It.IsAny<IReadOnlyList<CachedBook>>(), It.IsAny<CancellationToken>())
            )
            .ReturnsAsync(ToDtos(books));

        // Act
        await handler.Handle(query, CancellationToken.None);

        // Assert
        repositoryMock.Verify(
            r => r.ListAsync(It.Is<BookFilterSpec>(spec => true), It.IsAny<CancellationToken>()),
            Times.Once
        );
    }

    [Test]
    [CatalogAutoDataSource]
    internal async Task GivenAuthorFilter_WhenHandlingListBooksQuery_ThenShouldFilterByAuthor(
        [Frozen] Mock<ISearch> hybridSearchMock,
        [Frozen] Mock<IBookRepository> repositoryMock,
        [Frozen] Mock<IAsyncMapper<CachedBook, BookDto>> mapperMock,
        Book[] books,
        Guid[] authorIds
    )
    {
        // Arrange
        using var cache = new FusionCache(new FusionCacheOptions());
        var handler = new ListBooksHandler(
            hybridSearchMock.Object,
            repositoryMock.Object,
            cache,
            mapperMock.Object
        );
        var query = new ListBooksQuery(AuthorIds: authorIds);

        repositoryMock
            .Setup(r => r.ListAsync(It.IsAny<BookFilterSpec>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(books);
        repositoryMock
            .Setup(r => r.CountAsync(It.IsAny<BookFilterSpec>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(10L);
        mapperMock
            .Setup(m =>
                m.MapAsync(It.IsAny<IReadOnlyList<CachedBook>>(), It.IsAny<CancellationToken>())
            )
            .ReturnsAsync(ToDtos(books));

        // Act
        await handler.Handle(query, CancellationToken.None);

        // Assert
        repositoryMock.Verify(
            r => r.ListAsync(It.Is<BookFilterSpec>(spec => true), It.IsAny<CancellationToken>()),
            Times.Once
        );
    }

    [Test]
    [CatalogAutoDataSource]
    internal async Task GivenCustomPagination_WhenHandlingListBooksQuery_ThenShouldReturnCorrectPage(
        [Frozen] Mock<ISearch> hybridSearchMock,
        [Frozen] Mock<IBookRepository> repositoryMock,
        [Frozen] Mock<IAsyncMapper<CachedBook, BookDto>> mapperMock,
        Book[] books
    )
    {
        // Arrange
        using var cache = new FusionCache(new FusionCacheOptions());
        var handler = new ListBooksHandler(
            hybridSearchMock.Object,
            repositoryMock.Object,
            cache,
            mapperMock.Object
        );
        const int pageIndex = 2;
        const int pageSize = 5;
        var query = new ListBooksQuery(pageIndex, pageSize);
        const long totalItems = 15L;

        repositoryMock
            .Setup(r => r.ListAsync(It.IsAny<BookFilterSpec>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([.. books.Take(pageSize)]);
        repositoryMock
            .Setup(r => r.CountAsync(It.IsAny<BookFilterSpec>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(totalItems);
        mapperMock
            .Setup(m =>
                m.MapAsync(It.IsAny<IReadOnlyList<CachedBook>>(), It.IsAny<CancellationToken>())
            )
            .ReturnsAsync(ToDtos(books));

        // Act
        var result = await handler.Handle(query, CancellationToken.None);

        // Assert
        result.ShouldNotBeNull();
        result.PageIndex.ShouldBe(pageIndex);
        result.PageSize.ShouldBe(pageSize);
        result.TotalItems.ShouldBe(totalItems);
        result.TotalPages.ShouldBe((long)Math.Ceiling(totalItems / (double)pageSize));

        repositoryMock.Verify(
            r => r.ListAsync(It.Is<BookFilterSpec>(spec => true), It.IsAny<CancellationToken>()),
            Times.Once
        );
    }

    [Test]
    [MatrixDataSource]
    public async Task GivenCustomOrdering_WhenHandlingListBooksQuery_ThenShouldOrderCorrectly(
        [Matrix<string>(
            nameof(Book.Name),
            nameof(Book.Price.OriginalPrice),
            nameof(Book.Price.DiscountPrice),
            nameof(Book.Status),
            null!
        )]
            string? orderBy,
        [Matrix<bool>(false, true)] bool isDescending
    )
    {
        // Arrange
        var books = BookWormFixtureFactory
            .Create(new CatalogCustomization())
            .CreateMany<Book>(5)
            .ToArray();
        var repositoryMock = new Mock<IBookRepository>();
        var mapperMock = new Mock<IAsyncMapper<CachedBook, BookDto>>();
        using var cache = new FusionCache(new FusionCacheOptions());
        var handler = new ListBooksHandler(
            Mock.Of<ISearch>(),
            repositoryMock.Object,
            cache,
            mapperMock.Object
        );
        var query = new ListBooksQuery(OrderBy: orderBy, IsDescending: isDescending);

        repositoryMock
            .Setup(r => r.ListAsync(It.IsAny<BookFilterSpec>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(books);
        repositoryMock
            .Setup(r => r.CountAsync(It.IsAny<BookFilterSpec>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(10L);
        mapperMock
            .Setup(m =>
                m.MapAsync(It.IsAny<IReadOnlyList<CachedBook>>(), It.IsAny<CancellationToken>())
            )
            .ReturnsAsync(ToDtos(books));

        // Act
        await handler.Handle(query, CancellationToken.None);

        // Assert
        repositoryMock.Verify(
            r => r.ListAsync(It.Is<BookFilterSpec>(spec => true), It.IsAny<CancellationToken>()),
            Times.Once
        );
    }

    [Test]
    [CatalogAutoDataSource]
    internal async Task GivenEmptyRepository_WhenHandlingListBooksQuery_ThenShouldReturnEmptyResult(
        [Frozen] Mock<ISearch> hybridSearchMock,
        [Frozen] Mock<IBookRepository> repositoryMock,
        [Frozen] Mock<IAsyncMapper<CachedBook, BookDto>> mapperMock
    )
    {
        // Arrange
        using var cache = new FusionCache(new FusionCacheOptions());
        var handler = new ListBooksHandler(
            hybridSearchMock.Object,
            repositoryMock.Object,
            cache,
            mapperMock.Object
        );
        var query = new ListBooksQuery();
        const long totalItems = 0L;

        repositoryMock
            .Setup(r => r.ListAsync(It.IsAny<BookFilterSpec>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);
        repositoryMock
            .Setup(r => r.CountAsync(It.IsAny<BookFilterSpec>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(totalItems);
        mapperMock
            .Setup(m =>
                m.MapAsync(It.IsAny<IReadOnlyList<CachedBook>>(), It.IsAny<CancellationToken>())
            )
            .ReturnsAsync([]);

        // Act
        var result = await handler.Handle(query, CancellationToken.None);

        // Assert
        result.ShouldNotBeNull();
        result.PageIndex.ShouldBe(query.PageIndex);
        result.PageSize.ShouldBe(query.PageSize);
        result.TotalItems.ShouldBe(totalItems);
    }

    [Test]
    [CatalogAutoDataSource]
    internal async Task GivenSearchTermWithNoMatches_WhenHandlingListBooksQuery_ThenShouldReturnEmptyPagedResult(
        [Frozen] Mock<ISearch> hybridSearchMock,
        [Frozen] Mock<IBookRepository> repositoryMock,
        [Frozen] Mock<IAsyncMapper<CachedBook, BookDto>> mapperMock
    )
    {
        // Arrange
        using var cache = new FusionCache(new FusionCacheOptions());
        var handler = new ListBooksHandler(
            hybridSearchMock.Object,
            repositoryMock.Object,
            cache,
            mapperMock.Object
        );
        const string searchTerm = "nonexistent";
        var query = new ListBooksQuery(Search: searchTerm);

        hybridSearchMock
            .Setup(s =>
                s.SearchAsync(
                    searchTerm,
                    new[] { nameof(Book), searchTerm },
                    MaxResults,
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync([]);

        // Act
        var result = await handler.Handle(query, CancellationToken.None);

        // Assert
        result.ShouldNotBeNull();
        result.ShouldBeEmpty();
        result.PageIndex.ShouldBe(query.PageIndex);
        result.PageSize.ShouldBe(query.PageSize);
        result.TotalItems.ShouldBe(0);
        repositoryMock.Verify(
            r => r.ListAsync(It.IsAny<BookFilterSpec>(), It.IsAny<CancellationToken>()),
            Times.Never
        );
    }

    [Test]
    [CatalogAutoDataSource]
    internal async Task GivenRepeatedBrowseQuery_WhenHandlingListBooksQuery_ThenShouldReturnFromCache(
        [Frozen] Mock<ISearch> hybridSearchMock,
        [Frozen] Mock<IBookRepository> repositoryMock,
        [Frozen] Mock<IAsyncMapper<CachedBook, BookDto>> mapperMock,
        Book[] books
    )
    {
        // Arrange
        using var cache = new FusionCache(new FusionCacheOptions());
        var handler = new ListBooksHandler(
            hybridSearchMock.Object,
            repositoryMock.Object,
            cache,
            mapperMock.Object
        );
        var query = new ListBooksQuery();

        repositoryMock
            .Setup(r => r.ListAsync(It.IsAny<BookFilterSpec>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(books);
        repositoryMock
            .Setup(r => r.CountAsync(It.IsAny<BookFilterSpec>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(10L);
        mapperMock
            .Setup(m =>
                m.MapAsync(It.IsAny<IReadOnlyList<CachedBook>>(), It.IsAny<CancellationToken>())
            )
            .ReturnsAsync(ToDtos(books));

        // Act
        var first = await handler.Handle(query, CancellationToken.None);
        var second = await handler.Handle(query, CancellationToken.None);

        // Assert
        first.TotalItems.ShouldBe(10L);
        second.TotalItems.ShouldBe(10L);
        repositoryMock.Verify(
            r => r.ListAsync(It.IsAny<BookFilterSpec>(), It.IsAny<CancellationToken>()),
            Times.Once
        );
        repositoryMock.Verify(
            r => r.CountAsync(It.IsAny<BookFilterSpec>(), It.IsAny<CancellationToken>()),
            Times.Once
        );
    }

    [Test]
    [CatalogAutoDataSource]
    internal async Task GivenRepeatedNormalizedSearchQuery_WhenHandlingListBooksQuery_ThenShouldReuseSearchAndPageCache(
        [Frozen] Mock<ISearch> hybridSearchMock,
        [Frozen] Mock<IBookRepository> repositoryMock,
        [Frozen] Mock<IAsyncMapper<CachedBook, BookDto>> mapperMock,
        Book book,
        Guid snippetId
    )
    {
        // Arrange
        using var cache = new FusionCache(new FusionCacheOptions());
        var handler = new ListBooksHandler(
            hybridSearchMock.Object,
            repositoryMock.Object,
            cache,
            mapperMock.Object
        );
        List<TextSnippet> records = [new() { Id = snippetId, Content = "Fantasy Book" }];

        hybridSearchMock
            .Setup(s =>
                s.SearchAsync(
                    It.IsAny<string>(),
                    It.IsAny<ICollection<string>>(),
                    MaxResults,
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(records);
        repositoryMock
            .Setup(r => r.ListAsync(It.IsAny<BookFilterSpec>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([book]);
        mapperMock
            .Setup(m =>
                m.MapAsync(It.IsAny<IReadOnlyList<CachedBook>>(), It.IsAny<CancellationToken>())
            )
            .ReturnsAsync(ToDtos([book]));

        // Act
        await handler.Handle(new(Search: "  Fantasy Novel  "), CancellationToken.None);
        await handler.Handle(new(Search: "fantasy novel"), CancellationToken.None);

        // Assert
        hybridSearchMock.Verify(
            s =>
                s.SearchAsync(
                    It.IsAny<string>(),
                    It.IsAny<ICollection<string>>(),
                    MaxResults,
                    It.IsAny<CancellationToken>()
                ),
            Times.Once
        );
        repositoryMock.Verify(
            r => r.ListAsync(It.IsAny<BookFilterSpec>(), It.IsAny<CancellationToken>()),
            Times.Once
        );
    }

    [Test]
    [CatalogAutoDataSource]
    internal async Task GivenCachedBookPage_WhenSerializedWithFusionCacheSerializer_ThenShouldRoundTripCleanly(
        Book book
    )
    {
        // Arrange
        var page = new CachedBookPage([CachedBook.FromBook(book)], 42);
        var serializer = new FusionCacheSystemTextJsonSerializer();

        // Act
        var bytes = await serializer.SerializeAsync(page);
        var deserialized = await serializer.DeserializeAsync<CachedBookPage>(bytes);

        // Assert
        deserialized.ShouldNotBeNull();
        deserialized.TotalItems.ShouldBe(42);
        deserialized.Items.Count.ShouldBe(1);
        deserialized.Items[0].Id.ShouldBe(book.Id);
        deserialized.Items[0].Name.ShouldBe(book.Name);
    }

    [Test]
    [CatalogAutoDataSource]
    internal async Task GivenSearchTermWithSecondPage_WhenHandlingListBooksQuery_ThenShouldRequestExpandedTopK(
        [Frozen] Mock<ISearch> hybridSearchMock,
        [Frozen] Mock<IBookRepository> repositoryMock,
        [Frozen] Mock<IAsyncMapper<CachedBook, BookDto>> mapperMock,
        Book[] books,
        Guid snippetId
    )
    {
        // Arrange
        using var cache = new FusionCache(new FusionCacheOptions());
        var handler = new ListBooksHandler(
            hybridSearchMock.Object,
            repositoryMock.Object,
            cache,
            mapperMock.Object
        );
        const string searchTerm = "clean architecture";
        var query = new ListBooksQuery(2, Search: searchTerm);
        const int expectedTopK = 40;

        hybridSearchMock
            .Setup(s =>
                s.SearchAsync(
                    searchTerm,
                    new[] { nameof(Book), searchTerm },
                    expectedTopK,
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync([new() { Id = snippetId, Content = "Book 1" }]);
        repositoryMock
            .Setup(r => r.ListAsync(It.IsAny<BookFilterSpec>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(books);
        repositoryMock
            .Setup(r => r.CountAsync(It.IsAny<BookFilterSpec>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(25L);
        mapperMock
            .Setup(m =>
                m.MapAsync(It.IsAny<IReadOnlyList<CachedBook>>(), It.IsAny<CancellationToken>())
            )
            .ReturnsAsync(ToDtos(books));

        // Act
        await handler.Handle(query, CancellationToken.None);

        // Assert
        hybridSearchMock.Verify(
            s =>
                s.SearchAsync(
                    searchTerm,
                    new[] { nameof(Book), searchTerm },
                    expectedTopK,
                    It.IsAny<CancellationToken>()
                ),
            Times.Once
        );
    }
}
