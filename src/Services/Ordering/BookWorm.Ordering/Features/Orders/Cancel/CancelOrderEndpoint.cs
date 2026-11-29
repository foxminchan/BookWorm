namespace BookWorm.Ordering.Features.Orders.Cancel;

internal sealed class CancelOrderEndpoint : IEndpoint<Ok<OrderDetailDto>, OrderId, ISender>
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPatch(
                "/orders/{orderId}/cancel",
                async (
                    [Description("The unique identifier of the order to be cancelled")]
                        OrderId orderId,
                    ISender sender
                ) => await HandleAsync(orderId, sender)
            )
            .ProducesPatch<OrderDetailDto>(false)
            .WithIdempotency("The idempotency key of the order to be cancelled")
            .WithTags(nameof(Order))
            .WithName(nameof(CancelOrderEndpoint))
            .WithSummary("Cancel Order")
            .WithDescription("Cancel an order")
            .MapToApiVersion(ApiVersions.V1)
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
