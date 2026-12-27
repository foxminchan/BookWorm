namespace BookWorm.Basket.Features.Baskets;

internal static class ContractToDomainMapper
{
    extension(IReadOnlyList<BasketItemRequest> items)
    {
        public IReadOnlyList<BasketItem> ToBasketItem()
        {
            return [.. items.Select(item => new BasketItem(item.Id, item.Quantity))];
        }
    }
}
