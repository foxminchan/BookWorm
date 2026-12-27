namespace BookWorm.Basket.Features.Baskets.Update;

internal sealed class UpdateBasketValidator : AbstractValidator<UpdateBasketCommand>
{
    public UpdateBasketValidator()
    {
        RuleFor(x => x.Items).ApplyItemRules();
    }
}
