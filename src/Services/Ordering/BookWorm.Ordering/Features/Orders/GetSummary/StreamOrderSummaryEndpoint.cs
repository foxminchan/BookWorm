using Marten.AspNetCore;
using Microsoft.AspNetCore.Mvc;

namespace BookWorm.Ordering.Features.Orders.GetSummary;

internal sealed class StreamOrderSummaryEndpoint
    : IEndpoint<StreamAggregate<OrderSummaryView, OrderId>, OrderId, IQuerySession>
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet(
                "/orders/{id}/summary/stream",
                async (
                    [Description("The unique identifier of the order")] OrderId id,
                    [FromServices] IQuerySession querySession
                ) => await HandleAsync(id, querySession)
            )
            .WithTags(nameof(Order))
            .WithName(nameof(StreamOrderSummaryEndpoint))
            .WithSummary("Stream Order Summary View")
            .WithDescription(
                """
                Streams the raw JSON of the async-projected OrderSummaryView 
                aggregate directly from PostgreSQL by strong-typed OrderId 
                with ETag and If-None-Match support
                """
            )
            .MapToApiVersion(ApiVersions.V1)
            .RequireAuthorization(Authorization.Policies.Admin)
            .RequirePerUserRateLimit();
    }

    public Task<StreamAggregate<OrderSummaryView, OrderId>> HandleAsync(
        OrderId id,
        IQuerySession querySession,
        CancellationToken cancellationToken = default
    )
    {
        return Task.FromResult(
            new StreamAggregate<OrderSummaryView, OrderId>(querySession, id) { EmitETag = true }
        );
    }
}
