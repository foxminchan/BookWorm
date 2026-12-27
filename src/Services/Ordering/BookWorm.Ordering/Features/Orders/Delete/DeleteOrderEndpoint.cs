namespace BookWorm.Ordering.Features.Orders.Delete;

internal sealed class DeleteOrderEndpoint : IEndpoint<NoContent, OrderId, ISender>
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapDelete(
                OrderConstants.ItemRoute,
                async (
                    [Description("The unique identifier of the order to be deleted")] OrderId id,
                    ISender sender,
                    CancellationToken cancellationToken
                ) => await HandleAsync(id, sender, cancellationToken)
            )
            .ProducesDelete()
            .WithTags(OrderConstants.Tag)
            .WithName(nameof(DeleteOrderEndpoint))
            .WithSummary("Delete Order")
            .WithDescription("Delete an order by its unique identifier")
            .MapToApiVersion(ApiVersions.V1)
            .RequireAuthorization(Authorization.Policies.Admin)
            .RequireAuthorization(Authorization.Policies.Write)
            .RequirePerUserRateLimit();
    }

    public async Task<NoContent> HandleAsync(
        OrderId id,
        ISender sender,
        CancellationToken cancellationToken = default
    )
    {
        await sender.Send(new DeleteOrderCommand(id), cancellationToken);

        return TypedResults.NoContent();
    }
}
