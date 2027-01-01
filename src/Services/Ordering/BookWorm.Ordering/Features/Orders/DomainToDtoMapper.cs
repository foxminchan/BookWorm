using JasperFx.Events;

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
                [
                    .. model.OrderItems.Select(x => new OrderItemDto(
                        (Guid)x.BookId,
                        x.Quantity,
                        x.Price
                    )),
                ]
            );
        }
    }

    extension(IEvent @event)
    {
        private OrderEventHistoryDto ToOrderEventHistoryDto()
        {
            var (status, totalPrice) = @event.Data switch
            {
                OrderPlacedEvent placed => (Status.New, placed.Order.TotalPrice),
                OrderCompletedEvent completed => (Status.Completed, completed.Order.TotalPrice),
                OrderCancelledEvent cancelled => (Status.Cancelled, cancelled.Order.TotalPrice),
                _ => ((Status?)null, (decimal?)null),
            };

            return new(
                @event.Sequence,
                @event.Version,
                @event.EventTypeName,
                @event.Timestamp,
                status,
                totalPrice
            );
        }
    }

    extension(IEnumerable<IEvent> events)
    {
        internal IReadOnlyList<OrderEventHistoryDto> ToOrderEventHistoryDtos()
        {
            return [.. events.Select(e => e.ToOrderEventHistoryDto())];
        }
    }
}
