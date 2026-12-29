namespace BookWorm.Ordering.WebHooks.Features.Subscriptions.Update;

internal sealed class UpdateSubscriptionEndpoint
    : IEndpoint<Ok<WebhookSubscriptionDto>, Guid, UpdateSubscriptionRequest, ISender>
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPut(
                SubscriptionConstants.ItemRoute,
                async (
                    [Description("The unique identifier of the webhook subscription")] Guid id,
                    UpdateSubscriptionRequest request,
                    ISender sender,
                    CancellationToken cancellationToken
                ) => await HandleAsync(id, request, sender, cancellationToken)
            )
            .Produces<WebhookSubscriptionDto>()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesValidationProblem()
            .WithTags(SubscriptionConstants.Tag)
            .WithName(nameof(UpdateSubscriptionEndpoint))
            .WithSummary("Update Webhook Subscription")
            .WithDescription("Update a partner webhook subscription's URL, events, or status")
            .MapToApiVersion(ApiVersions.V1)
            .RequireAuthorization(Authorization.Policies.Admin)
            .RequireAuthorization(Authorization.Policies.Write)
            .RequirePerUserRateLimit();
    }

    public async Task<Ok<WebhookSubscriptionDto>> HandleAsync(
        Guid id,
        UpdateSubscriptionRequest request,
        ISender sender,
        CancellationToken cancellationToken = default
    )
    {
        var result = await sender.Send(
            new UpdateSubscriptionCommand(
                id,
                request.Name,
                request.TargetUrl,
                request.EventTypes,
                request.IsActive
            ),
            cancellationToken
        );

        return TypedResults.Ok(result);
    }
}
