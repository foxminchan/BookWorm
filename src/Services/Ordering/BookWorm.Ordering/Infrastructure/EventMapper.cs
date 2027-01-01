using BookWorm.Contracts;

namespace BookWorm.Ordering.Infrastructure;

internal sealed class EventMapper(EventUserContext eventUserContext) : IEventMapper
{
    public IIntegrationEvent MapToIntegrationEvent(DomainEvent @event)
    {
        var email = eventUserContext.Email;
        var fullName = eventUserContext.FullName;

        return @event switch
        {
            OrderPlacedEvent orderPlacedEvent => new UserCheckedOutIntegrationEvent(
                (Guid)orderPlacedEvent.Order.Id,
                (Guid)orderPlacedEvent.Order.BuyerId,
                fullName,
                email,
                orderPlacedEvent.Order.TotalPrice,
                OrderLineItemSerializer.Serialize(
                    orderPlacedEvent.Order.OrderItems.Select(item => new OrderLineItem(
                        (Guid)item.BookId,
                        item.Quantity
                    ))
                )
            ),
            OrderCancelledEvent orderCancelledEvent =>
                new OrderStatusChangedToCancelIntegrationEvent(
                    (Guid)orderCancelledEvent.Order.Id,
                    (Guid)orderCancelledEvent.Order.BuyerId,
                    fullName,
                    email,
                    orderCancelledEvent.Order.TotalPrice
                ),
            OrderCompletedEvent completedEvent => new OrderStatusChangedToCompleteIntegrationEvent(
                (Guid)completedEvent.Order.Id,
                (Guid)completedEvent.Order.BuyerId,
                fullName,
                email,
                completedEvent.Order.TotalPrice,
                OrderLineItemSerializer.Serialize(
                    completedEvent.Order.OrderItems.Select(item => new OrderLineItem(
                        (Guid)item.BookId,
                        item.Quantity
                    ))
                )
            ),
            _ => throw new ArgumentOutOfRangeException(nameof(@event), @event, null),
        };
    }
}
