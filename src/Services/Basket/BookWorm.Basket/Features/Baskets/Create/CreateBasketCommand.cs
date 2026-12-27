using Microsoft.Identity.Web;

namespace BookWorm.Basket.Features.Baskets.Create;

internal sealed record CreateBasketCommand(IReadOnlyList<BasketItemRequest> Items)
    : ICommand<CustomerId>;

internal sealed class CreateBasketHandler(
    IBasketRepository repository,
    ClaimsPrincipal claimsPrincipal
) : ICommandHandler<CreateBasketCommand, CustomerId>
{
    public async ValueTask<CustomerId> Handle(
        CreateBasketCommand request,
        CancellationToken cancellationToken
    )
    {
        var userId = claimsPrincipal.GetRequiredUserId();
        var fullName = claimsPrincipal[ClaimConstants.Name];
        var email = claimsPrincipal[ClaimTypes.Email];

        var basket = new CustomerBasket(userId, request.Items.ToBasketItem(), fullName, email);

        var result = await repository.CreateOrUpdateBasketAsync(basket);

        return result?.Id
            ?? throw new BasketCreatedException("An error occurred while creating the basket.");
    }
}
