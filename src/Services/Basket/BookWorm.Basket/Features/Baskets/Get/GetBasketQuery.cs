using BookWorm.Chassis.Utilities.Guards;

namespace BookWorm.Basket.Features.Baskets.Get;

internal sealed record GetBasketQuery : IQuery<CustomerBasketDto>;

internal sealed class GetBasketHandler(
    IBasketRepository repository,
    ClaimsPrincipal claimsPrincipal
) : IQueryHandler<GetBasketQuery, CustomerBasketDto>
{
    public async ValueTask<CustomerBasketDto> Handle(
        GetBasketQuery request,
        CancellationToken cancellationToken
    )
    {
        var userId = claimsPrincipal.GetRequiredUserId();

        var basket = await repository.GetBasketAsync(userId, cancellationToken);

        Guard.Against.NotFound(basket, userId);

        return basket.ToCustomerBasketDto();
    }
}
