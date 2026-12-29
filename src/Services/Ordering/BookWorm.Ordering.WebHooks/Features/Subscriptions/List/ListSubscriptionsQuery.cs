using BookWorm.Ordering.WebHooks.Domain.AggregatesModel.SubscriptionAggregate.Specifications;
using BookWorm.SharedKernel.Results;

namespace BookWorm.Ordering.WebHooks.Features.Subscriptions.List;

internal sealed record ListSubscriptionsQuery(
    [property: Description("Number of items to return in a single page of results")]
    [property: DefaultValue(Pagination.DefaultPageIndex)]
        int PageIndex = Pagination.DefaultPageIndex,
    [property: Description("Number of items to return in a single page of results")]
    [property: DefaultValue(Pagination.DefaultPageSize)]
        int PageSize = Pagination.DefaultPageSize
) : IQuery<PagedResult<WebhookSubscriptionDto>>;

internal sealed class ListSubscriptionsQueryHandler(IWebhookSubscriptionRepository repository)
    : IQueryHandler<ListSubscriptionsQuery, PagedResult<WebhookSubscriptionDto>>
{
    public async ValueTask<PagedResult<WebhookSubscriptionDto>> Handle(
        ListSubscriptionsQuery request,
        CancellationToken cancellationToken
    )
    {
        var subscriptions = await repository.ListAsync(
            new WebhookSubscriptionFilterSpec(request.PageIndex, request.PageSize),
            cancellationToken
        );

        var totalItems = await repository.CountAsync(cancellationToken);

        return
        [
            with(
                subscriptions.ToSubscriptionDtos(),
                request.PageIndex,
                request.PageSize,
                totalItems
            ),
        ];
    }
}
