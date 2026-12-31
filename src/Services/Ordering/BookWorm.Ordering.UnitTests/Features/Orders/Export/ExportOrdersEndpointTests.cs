using System.Text;
using BookWorm.Chassis.Data.Specification;
using BookWorm.Chassis.Endpoints;
using BookWorm.Constants.Core;
using BookWorm.Ordering.Domain.AggregatesModel.OrderAggregate;
using BookWorm.Ordering.Features.Orders;
using BookWorm.Ordering.Features.Orders.Export;
using Mediator;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace BookWorm.Ordering.UnitTests.Features.Orders.Export;

public sealed class ExportOrdersEndpointTests
{
    private readonly ExportOrdersEndpoint _endpoint = new();
    private readonly Mock<ISender> _senderMock = new();

    [Test]
    public async Task GivenOrderRows_WhenExecutingCsvResult_ThenShouldStreamUtf8BomHeadersAndEscapeFormulas()
    {
        // Arrange
        var query = new ExportOrdersQuery();
        var orderId = Guid.CreateVersion7();
        var createdAt = new DateTime(2026, 12, 31, 10, 30, 0, DateTimeKind.Utc);
        OrderExportRow[] rows = [new(orderId, createdAt, "=Completed", 123.45m)];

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
            .ShouldContain("attachment; filename=orders.csv");

        var bytes = body.ToArray();
        bytes.Length.ShouldBeGreaterThan(3);
        bytes[0].ShouldBe((byte)0xEF);
        bytes[1].ShouldBe((byte)0xBB);
        bytes[2].ShouldBe((byte)0xBF);

        var csv = Encoding.UTF8.GetString(bytes[3..]);
        csv.ShouldContain("Id,Date,Status,Total");
        csv.ShouldContain(orderId.ToString());
        csv.ShouldContain("'=Completed");
        csv.ShouldContain("123.45");
    }

    [Test]
    public void GivenEndpoint_WhenMappingEndpoint_ThenShouldRequireAdminPolicyAndHttpGet()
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
            $"/api/v{{version:apiVersion}}{OrderConstants.ExportRoute}"
        );

        var methodMetadata = routeEndpoint.Metadata.GetMetadata<IHttpMethodMetadata>();
        methodMetadata.ShouldNotBeNull();
        methodMetadata.HttpMethods.ShouldBe([HttpMethods.Get]);

        var authMetadata = routeEndpoint.Metadata.GetOrderedMetadata<IAuthorizeData>();
        authMetadata.ShouldContain(a => a.Policy == Authorization.Policies.Admin);
    }

    [Test]
    public async Task GivenExportQuery_WhenHandling_ThenShouldStreamFromRepository()
    {
        // Arrange
        var repositoryMock = new Mock<IOrderRepository>();
        var expected = new OrderExportRow(
            Guid.CreateVersion7(),
            new DateTime(2026, 12, 31, 8, 0, 0, DateTimeKind.Utc),
            "Completed",
            49.99m
        );

        repositoryMock
            .Setup(x =>
                x.StreamExportAsync(
                    It.IsAny<ISpecification<Order>>(),
                    CsvResults.DefaultMaxExportRows,
                    It.IsAny<CancellationToken>()
                )
            )
            .Returns(ToAsyncEnumerable([expected]));

        var handler = new ExportOrdersHandler(repositoryMock.Object);

        // Act
        var items = new List<OrderExportRow>();
        await foreach (
            var item in handler.Handle(
                new ExportOrdersQuery(Status.Completed),
                CancellationToken.None
            )
        )
        {
            items.Add(item);
        }

        // Assert
        items.ShouldBe([expected]);
    }

    [Test]
    public void GivenInvalidDateRange_WhenValidating_ThenShouldHaveValidationError()
    {
        // Arrange
        var validator = new ExportOrdersValidator();
        var from = new DateTime(2026, 12, 31, 0, 0, 0, DateTimeKind.Utc);
        var to = new DateTime(2026, 12, 30, 0, 0, 0, DateTimeKind.Utc);
        var query = new ExportOrdersQuery(FromDate: from, ToDate: to);

        // Act
        var result = validator.Validate(query);

        // Assert
        result.IsValid.ShouldBeFalse();
        result.Errors.ShouldContain(e => e.PropertyName == nameof(ExportOrdersQuery.ToDate));
    }

    [Test]
    public async Task GivenStreamThrowsBeforeFirstItem_WhenExecutingCsvResult_ThenShouldNotWriteCsvHeaders()
    {
        // Arrange
        var from = new DateTime(2026, 12, 31, 0, 0, 0, DateTimeKind.Utc);
        var to = new DateTime(2026, 12, 30, 0, 0, 0, DateTimeKind.Utc);
        var query = new ExportOrdersQuery(FromDate: from, ToDate: to);
        _senderMock
            .Setup(x => x.CreateStream(query, It.IsAny<CancellationToken>()))
            .Returns(ThrowingAsyncEnumerable<OrderExportRow>());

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
