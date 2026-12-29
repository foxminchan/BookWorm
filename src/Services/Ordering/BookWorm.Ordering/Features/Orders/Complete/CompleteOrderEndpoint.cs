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
                    [Description("The idempotency key of the order to be completed")]
                        string key,
                    [Description("The unique identifier of the order to be completed")]
                        OrderId orderId,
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
                "Complete an order with idempotency support; returns 422 Unprocessable Entity if the order cannot be completed"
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
