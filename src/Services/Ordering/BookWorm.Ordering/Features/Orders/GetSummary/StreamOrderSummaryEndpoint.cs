using Marten.AspNetCore;
using Microsoft.AspNetCore.Mvc;

namespace BookWorm.Ordering.Features.Orders.GetSummary;

internal sealed class StreamOrderSummaryEndpoint
    : IEndpoint<StreamAggregate<OrderSummaryView, OrderId>, OrderId, IQuerySession>
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet(
                OrderConstants.SummaryStreamRoute,
                async (
                    [Description("Order ID")] OrderId id,
                    [FromServices] IQuerySession querySession
                ) => await HandleAsync(id, querySession)
            )
            .WithTags(OrderConstants.Tag)
            .WithName(nameof(StreamOrderSummaryEndpoint))
            .WithSummary("Stream Order Summary View")
            .WithDescription(
                "Stream the projected OrderSummaryView JSON from PostgreSQL by OrderId, supporting ETag and If-None-Match"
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
