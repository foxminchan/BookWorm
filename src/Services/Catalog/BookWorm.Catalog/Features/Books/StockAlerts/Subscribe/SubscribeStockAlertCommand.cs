using System.Security.Claims;
using BookWorm.Catalog.Domain.AggregatesModel.StockAlertAggregate.Specifications;
using BookWorm.Chassis.CQRS;
using BookWorm.Chassis.Security.Extensions;
using BookWorm.Chassis.Utilities.Guards;
using Microsoft.Identity.Web;

namespace BookWorm.Catalog.Features.Books.StockAlerts.Subscribe;

[Transactional]
internal sealed record SubscribeStockAlertCommand(BookId BookId) : ICommand;

internal sealed class SubscribeStockAlertHandler(
    IBookRepository bookRepository,
    IStockAlertRepository stockAlertRepository,
    ClaimsPrincipal claimsPrincipal,
    TimeProvider timeProvider
) : ICommandHandler<SubscribeStockAlertCommand>
{
    public async ValueTask<Unit> Handle(
        SubscribeStockAlertCommand request,
        CancellationToken cancellationToken
    )
    {
        var userId = claimsPrincipal.GetRequiredUserId();
        var email = claimsPrincipal[ClaimTypes.Email];

        if (string.IsNullOrWhiteSpace(email))
        {
            throw new CatalogDomainException(
                "An email address is required to subscribe to stock alerts."
            );
        }

        var book = await bookRepository.GetSummaryByIdAsync(
            (Guid)request.BookId,
            cancellationToken
        );
        Guard.Against.NotFound(book, (Guid)request.BookId);

        if (book.Status == Status.InStock)
        {
            throw new CatalogDomainException(
                "Stock alerts can only be created for out-of-stock books."
            );
        }

        var fullName = claimsPrincipal[ClaimConstants.Name];
        var now = timeProvider.GetUtcNow().UtcDateTime;

        var existing = await stockAlertRepository.FirstOrDefaultAsync(
            new StockAlertFilterSpec(request.BookId, userId),
            cancellationToken
        );

        if (existing is not null)
        {
            if (existing.IsPending)
            {
                return Unit.Value;
            }

            existing.Reactivate(fullName, email, now);
            await stockAlertRepository.UnitOfWork.SaveEntitiesAsync(cancellationToken);
            return Unit.Value;
        }

        var alert = new StockAlert(request.BookId, userId, fullName, email, now);
        await stockAlertRepository.AddAsync(alert, cancellationToken);
        await stockAlertRepository.UnitOfWork.SaveEntitiesAsync(cancellationToken);

        return Unit.Value;
    }
}
