namespace BookWorm.Ordering.Features.Orders;

internal static class DomainToDtoMapper
{
    extension(Order model)
    {
        public OrderDetailDto ToOrderDetailDto()
        {
            return new(
                model.Id,
                model.CreatedAt,
                model.TotalPrice,
                model.Status,
                [.. model.OrderItems.Select(x => new OrderItemDto(x.BookId, x.Quantity, x.Price))]
            );
        }
    }
}
