using Microsoft.AspNetCore.Mvc;

namespace BookWorm.Ordering.Features.Orders.Cancel;

internal sealed class CancelOrderEndpoint : IEndpoint<Ok<OrderDetailDto>, OrderId, ISender>
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPatch(
                OrderConstants.CancelRoute,
                async (
                    [FromHeader(Name = Http.RequestIdHeader)]
                    [Description("Idempotency key for cancelling the order")]
                        string key,
                    [Description("Order ID to cancel")] OrderId orderId,
                    ISender sender,
                    CancellationToken cancellationToken
                ) => await HandleAsync(orderId, sender, cancellationToken)
            )
            .ProducesPatch<OrderDetailDto>()
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .WithIdempotency()
            .WithTags(OrderConstants.Tag)
            .WithName(nameof(CancelOrderEndpoint))
            .WithSummary("Cancel Order")
            .WithDescription(
                "Cancel an order (idempotent via Request-Id header); returns 422 Unprocessable Entity if it cannot be cancelled"
            )
            .MapToApiVersion(ApiVersions.V1)
            .RequireAuthorization()
            .RequireAuthorization(Authorization.Policies.Write)
            .RequirePerUserRateLimit();
    }

    public async Task<Ok<OrderDetailDto>> HandleAsync(
        OrderId orderId,
        ISender request,
        CancellationToken cancellationToken = default
    )
    {
        var result = await request.Send(new CancelOrderCommand((Guid)orderId), cancellationToken);

        return TypedResults.Ok(result);
    }
}
