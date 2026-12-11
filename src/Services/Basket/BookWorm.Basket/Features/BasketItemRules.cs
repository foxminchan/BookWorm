namespace BookWorm.Basket.Features;

internal static class BasketItemRules
{
    internal const int MaxDistinctItems = 100;

    extension<T>(IRuleBuilder<T, IReadOnlyList<BasketItemRequest>> ruleBuilder)
    {
        public void ApplyItemRules()
        {
            ruleBuilder
                .NotEmpty()
                .Must(items =>
                    items.Select(i => i.Id).Distinct(StringComparer.Ordinal).Count()
                    <= MaxDistinctItems
                )
                .WithMessage($"Basket cannot contain more than {MaxDistinctItems} distinct items.")
                .ForEach(itemRule =>
                    itemRule.ChildRules(basketItem =>
                    {
                        basketItem.RuleFor(a => a.Id).NotEmpty();
                        basketItem.RuleFor(a => a.Quantity).GreaterThan(0);
                    })
                );
        }
    }
}
