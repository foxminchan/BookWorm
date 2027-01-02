using System.Security.Claims;
using BookWorm.Catalog.Domain.AggregatesModel.StockAlertAggregate.Specifications;
using BookWorm.Chassis.Security.Extensions;

namespace BookWorm.Catalog.Features.Books.StockAlerts.GetStatus;

internal sealed record StockAlertStatusDto(bool IsSubscribed);

internal sealed record GetStockAlertStatusQuery(BookId BookId) : IQuery<StockAlertStatusDto>;

internal sealed class GetStockAlertStatusHandler(
    IStockAlertRepository stockAlertRepository,
    ClaimsPrincipal claimsPrincipal
) : IQueryHandler<GetStockAlertStatusQuery, StockAlertStatusDto>
{
    public async ValueTask<StockAlertStatusDto> Handle(
        GetStockAlertStatusQuery request,
        CancellationToken cancellationToken
    )
    {
        var userId = claimsPrincipal.GetRequiredUserId();

        var existing = await stockAlertRepository.FirstOrDefaultAsync(
            new StockAlertFilterSpec(request.BookId, userId),
            cancellationToken
        );

        return new(existing is { IsPending: true });
    }
}
