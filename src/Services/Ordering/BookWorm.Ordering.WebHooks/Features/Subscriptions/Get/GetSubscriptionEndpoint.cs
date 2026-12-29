namespace BookWorm.Ordering.WebHooks.Features.Subscriptions.Get;

internal sealed class GetSubscriptionEndpoint : IEndpoint<Ok<WebhookSubscriptionDto>, Guid, ISender>
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet(
                SubscriptionConstants.ItemRoute,
                async (
                    [Description("The unique identifier of the webhook subscription")] Guid id,
                    ISender sender,
                    CancellationToken cancellationToken
                ) => await HandleAsync(id, sender, cancellationToken)
            )
            .ProducesGet<WebhookSubscriptionDto>(hasNotFound: true)
            .WithTags(SubscriptionConstants.Tag)
            .WithName(nameof(GetSubscriptionEndpoint))
            .WithSummary("Get Webhook Subscription")
            .WithDescription("Get a webhook subscription by its unique identifier")
            .MapToApiVersion(ApiVersions.V1)
            .RequireAuthorization(Authorization.Policies.Admin)
            .RequirePerUserRateLimit();
    }

    public async Task<Ok<WebhookSubscriptionDto>> HandleAsync(
        Guid id,
        ISender sender,
        CancellationToken cancellationToken = default
    )
    {
        var result = await sender.Send(new GetSubscriptionQuery(id), cancellationToken);
        return TypedResults.Ok(result);
    }
}
