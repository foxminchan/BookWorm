namespace BookWorm.Ordering.Features.Buyers.Delete;

internal sealed class DeleteBuyerEndpoint : IEndpoint<NoContent, BuyerId, ISender>
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapDelete(
                BuyerConstants.ItemRoute,
                async (
                    [Description("Buyer ID to delete")] BuyerId id,
                    ISender sender,
                    CancellationToken cancellationToken
                ) => await HandleAsync(id, sender, cancellationToken)
            )
            .ProducesDelete()
            .ProducesProblem(StatusCodes.Status409Conflict)
            .WithTags(BuyerConstants.Tag)
            .WithName(nameof(DeleteBuyerEndpoint))
            .WithSummary("Delete Buyer")
            .WithDescription("Delete a buyer by ID; returns 409 Conflict if the buyer has orders")
            .MapToApiVersion(ApiVersions.V1)
            .RequireAuthorization(Authorization.Policies.Admin)
            .RequireAuthorization(Authorization.Policies.Write)
            .RequirePerUserRateLimit();
    }

    public async Task<NoContent> HandleAsync(
        BuyerId id,
        ISender sender,
        CancellationToken cancellationToken = default
    )
    {
        await sender.Send(new DeleteBuyerCommand(id), cancellationToken);

        return TypedResults.NoContent();
    }
}
