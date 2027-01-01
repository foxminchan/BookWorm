using Microsoft.AspNetCore.Mvc;

namespace BookWorm.Ordering.Features.Orders.Complete;

internal sealed class CompleteOrderEndpoint : IEndpoint<Ok<OrderDetailDto>, OrderId, ISender>
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPatch(
                OrderConstants.CompleteRoute,
                async (
                    [FromHeader(Name = Http.RequestIdHeader)]
                    [Description("Idempotency key for completing the order")]
                        string key,
                    [Description("Order ID to complete")] OrderId orderId,
                    ISender sender,
                    CancellationToken cancellationToken
                ) => await HandleAsync(orderId, sender, cancellationToken)
            )
            .ProducesPatch<OrderDetailDto>()
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .WithIdempotency()
            .WithTags(OrderConstants.Tag)
            .WithName(nameof(CompleteOrderEndpoint))
            .WithSummary("Complete Order")
            .WithDescription(
                "Complete an order (idempotent via Request-Id header); returns 422 Unprocessable Entity if it cannot be completed"
            )
            .MapToApiVersion(ApiVersions.V1)
            .RequireAuthorization(Authorization.Policies.Admin)
            .RequireAuthorization(Authorization.Policies.Write)
            .RequirePerUserRateLimit();
    }

    public async Task<Ok<OrderDetailDto>> HandleAsync(
        OrderId orderId,
        ISender request,
        CancellationToken cancellationToken = default
    )
    {
        var result = await request.Send(new CompleteOrderCommand((Guid)orderId), cancellationToken);

        return TypedResults.Ok(result);
    }
}
