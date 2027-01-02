namespace BookWorm.Basket.Features.Baskets;

internal static class DomainToDtoMapper
{
    extension(CustomerBasket model)
    {
        public CustomerBasketDto ToCustomerBasketDto()
        {
            return new(
                model.Id,
                [
                    .. model.Items.Select(x => new BasketItemDto(
                        x.Id.Value.ToString("D"),
                        x.Quantity
                    )),
                ]
            );
        }
    }
}
