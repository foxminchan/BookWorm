using BookWorm.SharedKernel.Results;

namespace BookWorm.Ordering.WebHooks.Features.Subscriptions.List;

internal sealed class ListSubscriptionsEndpoint
    : IEndpoint<Ok<PagedResult<WebhookSubscriptionDto>>, ListSubscriptionsQuery, ISender>
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet(
                SubscriptionConstants.Route,
                async (
                    [AsParameters] ListSubscriptionsQuery query,
                    ISender sender,
                    CancellationToken cancellationToken
                ) => await HandleAsync(query, sender, cancellationToken)
            )
            .ProducesGet<PagedResult<WebhookSubscriptionDto>>()
            .WithPaginationHeaders()
            .WithTags(SubscriptionConstants.Tag)
            .WithName(nameof(ListSubscriptionsEndpoint))
            .WithSummary("List Webhook Subscriptions")
            .WithDescription("List all registered partner webhook subscriptions with pagination")
            .MapToApiVersion(ApiVersions.V1)
            .RequireAuthorization(Authorization.Policies.Admin)
            .RequirePerUserRateLimit();
    }

    public async Task<Ok<PagedResult<WebhookSubscriptionDto>>> HandleAsync(
        ListSubscriptionsQuery query,
        ISender sender,
        CancellationToken cancellationToken = default
    )
    {
        var result = await sender.Send(query, cancellationToken);
        return TypedResults.Ok(result);
    }
}
