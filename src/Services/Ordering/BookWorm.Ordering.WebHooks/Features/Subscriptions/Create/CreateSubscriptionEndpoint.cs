using BookWorm.Ordering.WebHooks.Features.Subscriptions.Get;

namespace BookWorm.Ordering.WebHooks.Features.Subscriptions.Create;

internal sealed class CreateSubscriptionEndpoint
    : IEndpoint<
        Created<CreateWebhookSubscriptionResponse>,
        CreateSubscriptionCommand,
        ISender,
        LinkGenerator
    >
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost(
                SubscriptionConstants.Route,
                async (
                    CreateSubscriptionCommand command,
                    ISender sender,
                    LinkGenerator linker,
                    CancellationToken cancellationToken
                ) => await HandleAsync(command, sender, linker, cancellationToken)
            )
            .ProducesPost<CreateWebhookSubscriptionResponse>()
            .WithTags(SubscriptionConstants.Tag)
            .WithName(nameof(CreateSubscriptionEndpoint))
            .WithSummary("Create Webhook Subscription")
            .WithDescription(
                "Register a partner webhook endpoint for order lifecycle events. Returns the generated signing secret once."
            )
            .MapToApiVersion(ApiVersions.V1)
            .RequireAuthorization(Authorization.Policies.Admin)
            .RequireAuthorization(Authorization.Policies.Write)
            .RequirePerUserRateLimit();
    }

    public async Task<Created<CreateWebhookSubscriptionResponse>> HandleAsync(
        CreateSubscriptionCommand command,
        ISender sender,
        LinkGenerator linker,
        CancellationToken cancellationToken = default
    )
    {
        var result = await sender.Send(command, cancellationToken);
        var path = linker.GetPathByName(
            nameof(GetSubscriptionEndpoint),
            new { id = (Guid)result.Id }
        );

        return TypedResults.Created(path, result);
    }
}
