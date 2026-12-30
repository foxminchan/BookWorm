using BookWorm.Chassis.Utilities.Guards;
using Microsoft.Identity.Web;

namespace BookWorm.Basket.Features.Baskets.Update;

internal sealed record UpdateBasketCommand(IReadOnlyList<BasketItemRequest> Items) : ICommand;

internal sealed class UpdateBasketHandler(
    IBasketRepository repository,
    ClaimsPrincipal claimsPrincipal
) : ICommandHandler<UpdateBasketCommand>
{
    public async ValueTask<Unit> Handle(
        UpdateBasketCommand request,
        CancellationToken cancellationToken
    )
    {
        var userId = claimsPrincipal.GetRequiredUserId();

        var basket = await repository.GetBasketAsync(userId);

        Guard.Against.NotFound(basket, userId);

        var fullName = claimsPrincipal[ClaimConstants.Name];
        var email = claimsPrincipal[ClaimTypes.Email];

        basket.Update(request.Items.ToBasketItem(), fullName, email);

        var result = await repository.CreateOrUpdateBasketAsync(basket);

        return result is null
            ? throw new BasketCreatedException("An error occurred while updating the basket.")
            : Unit.Value;
    }
}
