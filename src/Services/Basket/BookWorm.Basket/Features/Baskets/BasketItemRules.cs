namespace BookWorm.Basket.Features.Baskets;

internal static class BasketItemRules
{
    private const int MaxDistinctItems = 100;

    extension<T>(IRuleBuilder<T, IReadOnlyList<BasketItemRequest>> ruleBuilder)
    {
        public void ApplyItemRules()
        {
            ruleBuilder
                .NotEmpty()
                .Must(items =>
                    items is null
                    || items.Select(i => i.Id).Distinct(StringComparer.Ordinal).Count()
                        <= MaxDistinctItems
                )
                .WithMessage($"Basket cannot contain more than {MaxDistinctItems} distinct items.")
                .Must(items =>
                    items is null
                    || items.Select(i => i.Id).Distinct(StringComparer.OrdinalIgnoreCase).Count()
                        == items.Count
                )
                .WithMessage("Basket cannot contain duplicate items.")
                .ForEach(itemRule =>
                    itemRule.ChildRules(basketItem =>
                    {
                        basketItem
                            .RuleFor(a => a.Id)
                            .NotEmpty()
                            .Must(id => Guid.TryParse(id, out _))
                            .WithMessage("Item ID must be a valid GUID.");
                        basketItem.RuleFor(a => a.Quantity).GreaterThan(0);
                    })
                );
        }
    }
}
