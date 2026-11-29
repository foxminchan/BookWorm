using BookWorm.Contracts;
using Microsoft.Identity.Web;

namespace BookWorm.Ordering.Infrastructure;

internal sealed class EventMapper(ClaimsPrincipal claimsPrincipal) : IEventMapper
{
    public IntegrationEvent MapToIntegrationEvent(DomainEvent @event)
    {
        return @event switch
        {
            OrderPlacedEvent orderPlacedEvent => new UserCheckedOutIntegrationEvent(
                (Guid)orderPlacedEvent.Order.Id,
                (Guid)orderPlacedEvent.Order.BuyerId,
                claimsPrincipal[ClaimConstants.Name],
                claimsPrincipal[ClaimTypes.Email],
                orderPlacedEvent.Order.TotalPrice
            ),
            OrderCancelledEvent orderCancelledEvent => MapOrderCancelled(orderCancelledEvent),
            OrderCompletedEvent completedEvent => MapOrderCompleted(completedEvent),
            _ => throw new ArgumentOutOfRangeException(nameof(@event), @event, null),
        };
    }

    private OrderStatusChangedToCancelIntegrationEvent MapOrderCancelled(
        OrderCancelledEvent orderCancelledEvent
    )
    {
        var (fullName, email) = ResolveCustomerContact(orderCancelledEvent.Order);

        return new(
            (Guid)orderCancelledEvent.Order.Id,
            (Guid)orderCancelledEvent.Order.BuyerId,
            fullName,
            email,
            orderCancelledEvent.Order.TotalPrice
        );
    }

    private OrderStatusChangedToCompleteIntegrationEvent MapOrderCompleted(
        OrderCompletedEvent completedEvent
    )
    {
        var (fullName, email) = ResolveCustomerContact(completedEvent.Order);

        return new(
            (Guid)completedEvent.Order.Id,
            (Guid)completedEvent.Order.BuyerId,
            fullName,
            email,
            completedEvent.Order.TotalPrice
        );
    }

    private (string? FullName, string? Email) ResolveCustomerContact(Order order)
    {
        var callerId = claimsPrincipal[ClaimTypes.NameIdentifier];
        if (
            !Guid.TryParse(callerId, out var parsedCallerId)
            || parsedCallerId != (Guid)order.BuyerId
        )
        {
            return (null, null);
        }

        return (claimsPrincipal[ClaimConstants.Name], claimsPrincipal[ClaimTypes.Email]);
    }
}
