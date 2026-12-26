namespace BookWorm.Basket.Features.Delete;

internal sealed class DeleteBasketEndpoint : IEndpoint<NoContent, ISender>
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapDelete(
                BasketConstants.Route,
                async (ISender sender, CancellationToken cancellationToken) =>
                    await HandleAsync(sender, cancellationToken)
            )
            .ProducesDelete()
            .WithTags(BasketConstants.Tag)
            .WithName(nameof(DeleteBasketEndpoint))
            .WithSummary("Delete Basket")
            .WithDescription("Delete a basket by its unique identifier")
            .MapToApiVersion(ApiVersions.V1)
            .RequireAuthorization(Authorization.Policies.Write)
            .RequirePerUserRateLimit();
    }

    public async Task<NoContent> HandleAsync(
        ISender request,
        CancellationToken cancellationToken = default
    )
    {
        await request.Send(new DeleteBasketCommand(), cancellationToken);

        return TypedResults.NoContent();
    }
}
