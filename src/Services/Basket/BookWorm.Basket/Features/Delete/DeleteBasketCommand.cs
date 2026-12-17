namespace BookWorm.Basket.Features.Delete;

public sealed record DeleteBasketCommand : ICommand;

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
        var userId = claimsPrincipal.GetAuthenticatedUserId();

        if (!await repository.DeleteBasketAsync(userId))
        {
            throw NotFoundException.For<CustomerBasket>(userId);
        }

        return Unit.Value;
    }
}
