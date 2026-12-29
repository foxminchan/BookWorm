namespace BookWorm.Ordering.WebHooks.Features.Subscriptions.RotateSecret;

internal sealed class RotateSecretEndpoint
    : IEndpoint<Ok<RotateWebhookSecretResponse>, Guid, RotateSecretRequest?, ISender>
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost(
                SubscriptionConstants.RotateSecretRoute,
                async (
                    [Description("The unique identifier of the webhook subscription")] Guid id,
                    RotateSecretRequest? request,
                    ISender sender,
                    CancellationToken cancellationToken
                ) => await HandleAsync(id, request, sender, cancellationToken)
            )
            .ProducesPostWithoutLocation<RotateWebhookSecretResponse>()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .WithTags(SubscriptionConstants.Tag)
            .WithName(nameof(RotateSecretEndpoint))
            .WithSummary("Rotate Webhook Signing Secret")
            .WithDescription(
                "Generate a new signing secret while keeping the previous secret active during the grace period"
            )
            .MapToApiVersion(ApiVersions.V1)
            .RequireAuthorization(Authorization.Policies.Admin)
            .RequireAuthorization(Authorization.Policies.Write)
            .RequirePerUserRateLimit();
    }

    public async Task<Ok<RotateWebhookSecretResponse>> HandleAsync(
        Guid id,
        RotateSecretRequest? request,
        ISender sender,
        CancellationToken cancellationToken = default
    )
    {
        var result = await sender.Send(
            new RotateSecretCommand(id, request?.GracePeriodHours),
            cancellationToken
        );
        return TypedResults.Ok(result);
    }
}
