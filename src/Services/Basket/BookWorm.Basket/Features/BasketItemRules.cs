namespace BookWorm.Basket.Features;

internal static class BasketItemRules
{
    internal const int MaxItems = 50;
    internal const int MaxQuantityPerItem = 99;

    extension<T>(IRuleBuilder<T, List<BasketItemRequest>> ruleBuilder)
    {
        public void ApplyItemRules()
        {
            ruleBuilder
                .NotEmpty()
                .Must(items => items is null || items.Count <= MaxItems)
                .WithMessage($"Basket cannot contain more than {MaxItems} items.")
                .ForEach(itemRule =>
                    itemRule.ChildRules(basketItem =>
                    {
                        basketItem.RuleFor(a => a.Id).NotEmpty();
                        basketItem
                            .RuleFor(a => a.Quantity)
                            .GreaterThan(0)
                            .LessThanOrEqualTo(MaxQuantityPerItem);
                    })
                );
        }
    }
}
