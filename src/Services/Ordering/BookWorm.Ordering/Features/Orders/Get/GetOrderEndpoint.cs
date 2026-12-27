namespace BookWorm.Ordering.Features.Orders.Get;

internal sealed class GetOrderEndpoint : IEndpoint<Ok<OrderDetailDto>, OrderId, ISender>
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet(
                OrderConstants.ItemRoute,
                async (
                    [Description("The unique identifier of the order to be retrieved")] OrderId id,
                    ISender sender,
                    CancellationToken cancellationToken
                ) => await HandleAsync(id, sender, cancellationToken)
            )
            .ProducesGet<OrderDetailDto>(hasNotFound: true)
            .WithTags(OrderConstants.Tag)
            .WithName(nameof(GetOrderEndpoint))
            .WithSummary("Get Order")
            .WithDescription("Get an order by its unique identifier")
            .MapToApiVersion(ApiVersions.V1)
            .RequireAuthorization()
            .RequirePerUserRateLimit();
    }

    public async Task<Ok<OrderDetailDto>> HandleAsync(
        OrderId id,
        ISender sender,
        CancellationToken cancellationToken = default
    )
    {
        var order = await sender.Send(new GetOrderQuery(id), cancellationToken);

        return TypedResults.Ok(order);
    }
}
