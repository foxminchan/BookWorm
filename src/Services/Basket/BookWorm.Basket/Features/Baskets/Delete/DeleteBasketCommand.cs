namespace BookWorm.Basket.Features.Baskets.Delete;

internal sealed record DeleteBasketCommand : ICommand;

internal sealed class DeleteBasketHandler(
    IBasketRepository repository,
    ClaimsPrincipal claimsPrincipal
) : ICommandHandler<DeleteBasketCommand>
{
    public async ValueTask<Unit> Handle(
        DeleteBasketCommand request,
        CancellationToken cancellationToken
    )
    {
        var userId = claimsPrincipal.GetRequiredUserId();

        if (!await repository.DeleteBasketAsync(userId, cancellationToken))
        {
            throw NotFoundException.For<CustomerBasket>(userId);
        }

        return Unit.Value;
    }
}
