using BookWorm.Chassis.Utilities.Guards;
using BookWorm.Ordering.Extensions;

namespace BookWorm.Ordering.Features.Buyers.Get;

internal sealed record GetBuyerQuery(
    [property: Description(OrderingDescriptions.AdminOnlyOtherUsersData)] Guid? Id = null
) : IQuery<BuyerDto>;

internal sealed class GetBuyerHandler(IBuyerRepository repository, ClaimsPrincipal claimsPrincipal)
    : IQueryHandler<GetBuyerQuery, BuyerDto>
{
    public async ValueTask<BuyerDto> Handle(
        GetBuyerQuery request,
        CancellationToken cancellationToken
    )
    {
        var buyerId =
            claimsPrincipal.HasRole(Authorization.Roles.Admin) && request.Id is { } id
                ? id
                : (Guid)claimsPrincipal.GetUserId().ToBuyerId();

        var result = await repository.GetByIdAsync(buyerId, cancellationToken);

        Guard.Against.NotFound(result, buyerId);

        return result.ToBuyerDto();
    }
}
