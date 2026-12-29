namespace BookWorm.Ordering.WebHooks.Features.Deliveries.Replay;

internal sealed class ReplayDeliveryEndpoint : IEndpoint<Accepted, Guid, ISender>
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost(
                DeliveryConstants.ReplayRoute,
                async (
                    [Description("The unique identifier of the webhook delivery to replay")]
                        Guid id,
                    ISender sender,
                    CancellationToken cancellationToken
                ) => await HandleAsync(id, sender, cancellationToken)
            )
            .Produces(StatusCodes.Status202Accepted)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .WithTags(DeliveryConstants.Tag)
            .WithName(nameof(ReplayDeliveryEndpoint))
            .WithSummary("Replay Webhook Delivery")
            .WithDescription("Re-enqueue a failed or dead-lettered webhook delivery")
            .MapToApiVersion(ApiVersions.V1)
            .RequireAuthorization(Authorization.Policies.Admin)
            .RequireAuthorization(Authorization.Policies.Write)
            .RequirePerUserRateLimit();
    }

    public async Task<Accepted> HandleAsync(
        Guid id,
        ISender sender,
        CancellationToken cancellationToken = default
    )
    {
        await sender.Send(new ReplayDeliveryCommand(id), cancellationToken);
        return TypedResults.Accepted((string?)null);
    }
}
