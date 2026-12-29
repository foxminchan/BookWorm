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
                    [Description("The idempotency key of the order to be cancelled")]
                        string key,
                    [Description("The unique identifier of the order to be cancelled")]
                        OrderId orderId,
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
                "Cancel an order with idempotency support; returns 422 Unprocessable Entity if the order cannot be cancelled"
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
