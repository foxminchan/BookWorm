namespace BookWorm.Basket.Features.Baskets;

internal static class ContractToDomainMapper
{
    extension(IReadOnlyList<BasketItemRequest> items)
    {
        public IReadOnlyList<BasketItem> ToBasketItem()
        {
            return
            [
                .. items.Select(item => new BasketItem(
                    Guid.TryParse(item.Id, out var parsedId) ? parsedId.ToString("D") : item.Id,
                    item.Quantity
                )),
            ];
        }
    }
}
