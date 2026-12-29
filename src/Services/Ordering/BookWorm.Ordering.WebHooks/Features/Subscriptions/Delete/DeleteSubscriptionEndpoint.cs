namespace BookWorm.Ordering.WebHooks.Features.Subscriptions.Delete;

internal sealed class DeleteSubscriptionEndpoint : IEndpoint<NoContent, Guid, ISender>
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapDelete(
                SubscriptionConstants.ItemRoute,
                async (
                    [Description("The unique identifier of the webhook subscription to delete")]
                        Guid id,
                    ISender sender,
                    CancellationToken cancellationToken
                ) => await HandleAsync(id, sender, cancellationToken)
            )
            .ProducesDelete()
            .WithTags(SubscriptionConstants.Tag)
            .WithName(nameof(DeleteSubscriptionEndpoint))
            .WithSummary("Delete Webhook Subscription")
            .WithDescription("Delete a partner webhook subscription and its delivery logs")
            .MapToApiVersion(ApiVersions.V1)
            .RequireAuthorization(Authorization.Policies.Admin)
            .RequireAuthorization(Authorization.Policies.Write)
            .RequirePerUserRateLimit();
    }

    public async Task<NoContent> HandleAsync(
        Guid id,
        ISender sender,
        CancellationToken cancellationToken = default
    )
    {
        await sender.Send(new DeleteSubscriptionCommand(id), cancellationToken);
        return TypedResults.NoContent();
    }
}
