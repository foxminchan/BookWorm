using BookWorm.Ordering.WebHooks.Domain.AggregatesModel.DeliveryAggregate.Specifications;
using BookWorm.SharedKernel.Results;

namespace BookWorm.Ordering.WebHooks.Features.Deliveries.List;

internal sealed record ListDeliveriesQuery(
    Guid SubscriptionId,
    WebhookDeliveryStatus? Status = null,
    [property: DefaultValue(Pagination.DefaultPageIndex)]
        int PageIndex = Pagination.DefaultPageIndex,
    [property: DefaultValue(Pagination.DefaultPageSize)] int PageSize = Pagination.DefaultPageSize
) : IQuery<PagedResult<WebhookDeliveryDto>>;

internal sealed class ListDeliveriesQueryHandler(
    IWebhookSubscriptionRepository subscriptionRepository,
    IWebhookDeliveryRepository deliveryRepository
) : IQueryHandler<ListDeliveriesQuery, PagedResult<WebhookDeliveryDto>>
{
    public async ValueTask<PagedResult<WebhookDeliveryDto>> Handle(
        ListDeliveriesQuery request,
        CancellationToken cancellationToken
    )
    {
        var subscription = await subscriptionRepository.GetByIdAsync(
            request.SubscriptionId,
            cancellationToken
        );

        if (subscription is null)
        {
            throw new NotFoundException(
                $"Webhook subscription with id {request.SubscriptionId} not found."
            );
        }

        var subscriptionId = WebhookSubscriptionId.From(request.SubscriptionId);

        var deliveries = await deliveryRepository.ListAsync(
            new WebhookDeliveryFilterSpec(
                subscriptionId,
                request.Status,
                request.PageIndex,
                request.PageSize
            ),
            cancellationToken
        );

        var totalItems = await deliveryRepository.CountAsync(
            subscriptionId,
            request.Status,
            cancellationToken
        );

        return [with(deliveries.ToDeliveryDtos(), request.PageIndex, request.PageSize, totalItems)];
    }
}
