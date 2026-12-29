using BookWorm.SharedKernel.Results;

namespace BookWorm.Ordering.WebHooks.Features.Deliveries.List;

internal sealed record ListDeliveriesFilter(
    [property: Description("Optional delivery status filter")] WebhookDeliveryStatus? Status = null,
    [property: Description("Page index (1-based)")]
    [property: DefaultValue(Pagination.DefaultPageIndex)]
        int PageIndex = Pagination.DefaultPageIndex,
    [property: Description("Page size")]
    [property: DefaultValue(Pagination.DefaultPageSize)]
        int PageSize = Pagination.DefaultPageSize
);

internal sealed class ListDeliveriesEndpoint
    : IEndpoint<Ok<PagedResult<WebhookDeliveryDto>>, Guid, ListDeliveriesFilter, ISender>
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet(
                DeliveryConstants.Route,
                async (
                    [Description("The unique identifier of the webhook subscription")]
                        Guid subscriptionId,
                    [AsParameters] ListDeliveriesFilter filter,
                    ISender sender,
                    CancellationToken cancellationToken
                ) => await HandleAsync(subscriptionId, filter, sender, cancellationToken)
            )
            .ProducesGet<PagedResult<WebhookDeliveryDto>>(hasNotFound: true)
            .WithPaginationHeaders()
            .WithTags(DeliveryConstants.Tag)
            .WithName(nameof(ListDeliveriesEndpoint))
            .WithSummary("List Webhook Deliveries")
            .WithDescription("List delivery attempts for a webhook subscription")
            .MapToApiVersion(ApiVersions.V1)
            .RequireAuthorization(Authorization.Policies.Admin)
            .RequirePerUserRateLimit();
    }

    public async Task<Ok<PagedResult<WebhookDeliveryDto>>> HandleAsync(
        Guid subscriptionId,
        ListDeliveriesFilter filter,
        ISender sender,
        CancellationToken cancellationToken = default
    )
    {
        var query = new ListDeliveriesQuery(
            subscriptionId,
            filter.Status,
            filter.PageIndex,
            filter.PageSize
        );

        var result = await sender.Send(query, cancellationToken);
        return TypedResults.Ok(result);
    }
}
