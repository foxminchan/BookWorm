using BookWorm.Ordering.Domain.AggregatesModel.OrderAggregate.Specifications;
using BookWorm.Ordering.Extensions;
using BookWorm.SharedKernel.Results;

namespace BookWorm.Ordering.Features.Orders.List;

public sealed record ListOrdersQuery(
    [property: Description("Number of items to return in a single page of results")]
    [property: DefaultValue(Pagination.DefaultPageIndex)]
        int PageIndex = Pagination.DefaultPageIndex,
    [property: Description("Number of items to return in a single page of results")]
    [property: DefaultValue(Pagination.DefaultPageSize)]
        int PageSize = Pagination.DefaultPageSize,
    [property: Description("Status to filter results by")]
    [property: DefaultValue(null)]
        Status? Status = null,
    [property: Description("Buyer ID to filter results by")]
    [property: DefaultValue(null)]
        Guid? BuyerId = null
) : IQuery<PagedResult<OrderDto>>;

internal sealed class ListOrdersHandler(
    IOrderRepository repository,
    ClaimsPrincipal claimsPrincipal
) : IQueryHandler<ListOrdersQuery, PagedResult<OrderDto>>
{
    public async ValueTask<PagedResult<OrderDto>> Handle(
        ListOrdersQuery request,
        CancellationToken cancellationToken
    )
    {
        if (!claimsPrincipal.HasRole(Authorization.Roles.Admin))
        {
            request = request with
            {
                BuyerId = (Guid)claimsPrincipal[ClaimTypes.NameIdentifier].ToBuyerId(),
            };
        }

        var filterSpec = new OrderFilterSpec(
            request.PageIndex,
            request.PageSize,
            request.Status,
            request.BuyerId
        );

        var orders = await repository.ListSummariesAsync(filterSpec, cancellationToken);

        var countSpec = new OrderFilterSpec(request.Status, request.BuyerId);

        var totalItems = await repository.CountAsync(countSpec, cancellationToken);

        return
        [
            with(
                [.. orders.Select(o => new OrderDto(o.Id, o.Date, o.Total, o.Status))],
                request.PageIndex,
                request.PageSize,
                totalItems
            ),
        ];
    }
}
