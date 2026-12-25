using BookWorm.Ordering.Domain.AggregatesModel.OrderAggregate;
using BookWorm.Ordering.Features.Orders.GetSummary;
using BookWorm.Ordering.Infrastructure.EventStore.Projections;
using Marten;
using Marten.AspNetCore;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace BookWorm.Ordering.UnitTests.Features.Orders.GetSummary;

public sealed class StreamOrderSummaryEndpointTests
{
    private readonly StreamOrderSummaryEndpoint _endpoint = new();
    private readonly OrderId _orderId = OrderId.From(Guid.CreateVersion7());
    private readonly Mock<IQuerySession> _querySessionMock = new();

    [Test]
    public void GivenEndpointRouteBuilder_WhenMappingEndpoint_ThenShouldRegisterStreamSummaryRoute()
    {
        var builder = WebApplication.CreateBuilder();
        builder.Services.AddApiVersioning();
        builder.Services.AddSingleton(_querySessionMock.Object);
        using var app = builder.Build();

        var group = app.NewVersionedApi().MapGroup("/api/v{version:apiVersion}");
        _endpoint.MapEndpoint(group);

        var endpoints = ((IEndpointRouteBuilder)app)
            .DataSources.SelectMany(ds => ds.Endpoints)
            .OfType<RouteEndpoint>()
            .ToList();

        var endpoint = endpoints.SingleOrDefault(e =>
            e.RoutePattern.RawText == "/api/v{version:apiVersion}/orders/{id}/summary/stream"
        );
        endpoint.ShouldNotBeNull();

        var produces = endpoint.Metadata.OfType<IProducesResponseTypeMetadata>().ToList();
        produces.ShouldContain(m => m.StatusCode == StatusCodes.Status200OK);
        produces.ShouldContain(m => m.StatusCode == StatusCodes.Status304NotModified);
        produces.ShouldContain(m => m.StatusCode == StatusCodes.Status404NotFound);
    }

    [Test]
    public async Task GivenValidOrderId_WhenHandlingStreamOrderSummaryRequest_ThenShouldReturnStreamAggregateWithETag()
    {
        // Act
        var result = await _endpoint.HandleAsync(_orderId, _querySessionMock.Object);

        // Assert
        result.ShouldBeOfType<StreamAggregate<OrderSummaryView, OrderId>>();
        result.EmitETag.ShouldBeTrue();
    }
}
