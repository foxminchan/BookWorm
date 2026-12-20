using BookWorm.Ordering.Domain.AggregatesModel.BuyerAggregate.Specifications;
using BookWorm.SharedKernel.Results;

namespace BookWorm.Ordering.Features.Buyers.List;

internal sealed record ListBuyersQuery(
    [property: Description("Number of items to return in a single page of results")]
    [property: DefaultValue(Pagination.DefaultPageIndex)]
        int PageIndex = Pagination.DefaultPageIndex,
    [property: Description("Number of items to return in a single page of results")]
    [property: DefaultValue(Pagination.DefaultPageSize)]
        int PageSize = Pagination.DefaultPageSize
) : IQuery<PagedResult<BuyerDto>>;

internal sealed class ListBuyersQueryHandler(IBuyerRepository repository)
    : IQueryHandler<ListBuyersQuery, PagedResult<BuyerDto>>
{
    public async ValueTask<PagedResult<BuyerDto>> Handle(
        ListBuyersQuery request,
        CancellationToken cancellationToken
    )
    {
        var buyers = await repository.ListAsync(
            new BuyerFilterSpec(request.PageIndex, request.PageSize),
            cancellationToken
        );

        var totalItems = await repository.CountAsync(cancellationToken);

        return [with(buyers.ToBuyerDtos(), request.PageIndex, request.PageSize, totalItems)];
    }
}
