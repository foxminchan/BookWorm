using System.Security.Claims;
using BookWorm.Catalog.Domain.AggregatesModel.StockAlertAggregate.Specifications;
using BookWorm.Chassis.CQRS;
using BookWorm.Chassis.Security.Extensions;

namespace BookWorm.Catalog.Features.Books.StockAlerts.Unsubscribe;

[Transactional]
internal sealed record UnsubscribeStockAlertCommand(BookId BookId) : ICommand;

internal sealed class UnsubscribeStockAlertHandler(
    IStockAlertRepository stockAlertRepository,
    ClaimsPrincipal claimsPrincipal
) : ICommandHandler<UnsubscribeStockAlertCommand>
{
    public async ValueTask<Unit> Handle(
        UnsubscribeStockAlertCommand request,
        CancellationToken cancellationToken
    )
    {
        var userId = claimsPrincipal.GetRequiredUserId();

        var existing = await stockAlertRepository.FirstOrDefaultAsync(
            new StockAlertFilterSpec(request.BookId, userId),
            cancellationToken
        );

        if (existing is null)
        {
            return Unit.Value;
        }

        stockAlertRepository.Remove(existing);
        await stockAlertRepository.UnitOfWork.SaveEntitiesAsync(cancellationToken);

        return Unit.Value;
    }
}
