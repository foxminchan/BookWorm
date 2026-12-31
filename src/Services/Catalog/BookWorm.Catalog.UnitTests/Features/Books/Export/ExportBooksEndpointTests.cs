using System.Text;
using BookWorm.Catalog.Domain.AggregatesModel.BookAggregate;
using BookWorm.Catalog.Features.Books;
using BookWorm.Catalog.Features.Books.Export;
using BookWorm.Chassis.AI.Search;
using BookWorm.Chassis.Data.Specification;
using BookWorm.Chassis.Endpoints;
using BookWorm.Constants.Core;
using Mediator;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using ZiggyCreatures.Caching.Fusion;

namespace BookWorm.Catalog.UnitTests.Features.Books.Export;

public sealed class ExportBooksEndpointTests
{
    private readonly ExportBooksEndpoint _endpoint = new();
    private readonly Mock<ISender> _senderMock = new();

    [Test]
    public async Task GivenBookRows_WhenExecutingCsvResult_ThenShouldStreamUtf8BomHeadersAndEscapeFormulas()
    {
        // Arrange
        var query = new ExportBooksQuery();
        var bookId = Guid.CreateVersion7();
        BookExportRow[] rows =
        [
            new(
                bookId,
                "=HYPERLINK(\"http://evil\")",
                "InStock",
                19.99m,
                14.50m,
                "+Fiction",
                "@Acme",
                "Jane Doe; -Evil",
                4.5,
                10
            ),
        ];

        _senderMock
            .Setup(x => x.CreateStream(query, It.IsAny<CancellationToken>()))
            .Returns(ToAsyncEnumerable(rows));

        var httpContext = new DefaultHttpContext
        {
            RequestServices = new ServiceCollection().AddLogging().BuildServiceProvider(),
        };
        await using var body = new MemoryStream();
        httpContext.Response.Body = body;

        // Act
        var result = await _endpoint.HandleAsync(query, _senderMock.Object);
        await result.ExecuteAsync(httpContext);

        // Assert
        httpContext.Response.ContentType.ShouldBe(CsvResults.ContentType);
        httpContext.Response.Headers.CacheControl.ToString().ShouldBe("no-store");
        httpContext.Response.Headers.XContentTypeOptions.ToString().ShouldBe("nosniff");
        httpContext
            .Response.Headers.ContentDisposition.ToString()
            .ShouldContain("attachment; filename=catalog.csv");

        var bytes = body.ToArray();
        bytes.Length.ShouldBeGreaterThan(3);
        bytes[0].ShouldBe((byte)0xEF);
        bytes[1].ShouldBe((byte)0xBB);
        bytes[2].ShouldBe((byte)0xBF);

        var csv = Encoding.UTF8.GetString(bytes[3..]);
        csv.ShouldContain(
            "Id,Name,Status,Price,PriceSale,Category,Publisher,Authors,AverageRating,TotalReviews"
        );
        csv.ShouldContain(bookId.ToString());
        csv.ShouldContain("\"'=HYPERLINK(\"\"http://evil\"\")\"");
        csv.ShouldContain("'+Fiction");
        csv.ShouldContain("'@Acme");
        csv.ShouldContain("19.99");
        csv.ShouldContain("14.5");
        csv.ShouldContain("4.5");
    }

    [Test]
    public void GivenEndpoint_WhenMappingEndpoint_ThenShouldRequireBusinessUserPolicyAndHttpGet()
    {
        // Arrange
        var builder = WebApplication.CreateSlimBuilder();
        builder.Services.AddApiVersioning();
        builder.Services.AddSingleton(_senderMock.Object);
        var app = builder.Build();
        var group = app.NewVersionedApi().MapGroup("/api/v{version:apiVersion}");

        // Act
        _endpoint.MapEndpoint(group);

        // Assert
        var routeEndpoint = ((IEndpointRouteBuilder)app)
            .DataSources.SelectMany(ds => ds.Endpoints)
            .OfType<RouteEndpoint>()
            .ShouldHaveSingleItem();

        routeEndpoint.RoutePattern.RawText.ShouldBe(
            $"/api/v{{version:apiVersion}}{BookConstants.ExportRoute}"
        );

        var methodMetadata = routeEndpoint.Metadata.GetMetadata<IHttpMethodMetadata>();
        methodMetadata.ShouldNotBeNull();
        methodMetadata.HttpMethods.ShouldBe([HttpMethods.Get]);

        var authMetadata = routeEndpoint.Metadata.GetOrderedMetadata<IAuthorizeData>();
        authMetadata.ShouldContain(a => a.Policy == Authorization.Policies.BusinessUser);
    }

    [Test]
    public async Task GivenExportQuery_WhenHandling_ThenShouldStreamFromRepository()
    {
        // Arrange
        var searchMock = new Mock<ISearch>();
        var repositoryMock = new Mock<IBookRepository>();
        using var cache = new FusionCache(new FusionCacheOptions());
        var expected = new BookExportRow(
            Guid.CreateVersion7(),
            "Clean Architecture",
            "InStock",
            29.99m,
            null,
            "Software",
            "Prentice Hall",
            "Robert C. Martin",
            4.8,
            42
        );

        repositoryMock
            .Setup(x =>
                x.StreamExportAsync(
                    It.IsAny<ISpecification<Book>>(),
                    CsvResults.DefaultMaxExportRows,
                    It.IsAny<CancellationToken>()
                )
            )
            .Returns(ToAsyncEnumerable([expected]));

        var handler = new ExportBooksHandler(searchMock.Object, repositoryMock.Object, cache);

        // Act
        var items = new List<BookExportRow>();
        await foreach (var item in handler.Handle(new ExportBooksQuery(), CancellationToken.None))
        {
            items.Add(item);
        }

        // Assert
        items.ShouldBe([expected]);
        searchMock.VerifyNoOtherCalls();
    }

    [Test]
    public void GivenInvalidPriceRange_WhenValidating_ThenShouldHaveValidationError()
    {
        // Arrange
        var validator = new ExportBooksValidator();
        var query = new ExportBooksQuery(MinPrice: 50m, MaxPrice: 10m);

        // Act
        var result = validator.Validate(query);

        // Assert
        result.IsValid.ShouldBeFalse();
        result.Errors.ShouldContain(e => e.PropertyName == nameof(ExportBooksQuery.MaxPrice));
    }

    [Test]
    public async Task GivenStreamThrowsBeforeFirstItem_WhenExecutingCsvResult_ThenShouldNotWriteCsvHeaders()
    {
        // Arrange
        var query = new ExportBooksQuery(MinPrice: 50m, MaxPrice: 10m);
        _senderMock
            .Setup(x => x.CreateStream(query, It.IsAny<CancellationToken>()))
            .Returns(ThrowingAsyncEnumerable<BookExportRow>());

        var httpContext = new DefaultHttpContext
        {
            RequestServices = new ServiceCollection().AddLogging().BuildServiceProvider(),
        };
        await using var body = new MemoryStream();
        httpContext.Response.Body = body;

        var result = await _endpoint.HandleAsync(query, _senderMock.Object);

        // Act & Assert
        await Should.ThrowAsync<FluentValidation.ValidationException>(() =>
            result.ExecuteAsync(httpContext)
        );
        httpContext.Response.ContentType.ShouldBeNull();
        httpContext.Response.Headers.CacheControl.ToString().ShouldBeEmpty();
        httpContext.Response.Headers.XContentTypeOptions.ToString().ShouldBeEmpty();
        body.Length.ShouldBe(0);
    }

    private static IAsyncEnumerable<T> ThrowingAsyncEnumerable<T>()
    {
        var enumeratorMock = new Mock<IAsyncEnumerator<T>>();
        enumeratorMock
            .Setup(x => x.MoveNextAsync())
            .Returns(() =>
                ValueTask.FromException<bool>(
                    new FluentValidation.ValidationException("Validation failed")
                )
            );

        var enumerableMock = new Mock<IAsyncEnumerable<T>>();
        enumerableMock
            .Setup(x => x.GetAsyncEnumerator(It.IsAny<CancellationToken>()))
            .Returns(enumeratorMock.Object);

        return enumerableMock.Object;
    }

    private static async IAsyncEnumerable<T> ToAsyncEnumerable<T>(IEnumerable<T> items)
    {
        foreach (var item in items)
        {
            await Task.Yield();
            yield return item;
        }
    }
}
