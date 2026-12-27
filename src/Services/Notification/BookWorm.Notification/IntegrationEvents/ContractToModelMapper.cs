namespace BookWorm.Notification.IntegrationEvents;

internal static class ContractToModelMapper
{
    private const string Customer = nameof(Customer);

    extension(CancelOrderCommand command)
    {
        public Order ToOrder()
        {
            return new(
                OrderId.From(command.OrderId),
                command.FullName ?? Customer,
                command.TotalMoney,
                Status.Canceled
            );
        }
    }

    extension(PlaceOrderCommand command)
    {
        public Order ToOrder()
        {
            return new(
                OrderId.From(command.OrderId),
                command.FullName ?? Customer,
                command.TotalMoney,
                Status.New
            );
        }
    }

    extension(CompleteOrderCommand command)
    {
        public Order ToOrder()
        {
            return new(
                OrderId.From(command.OrderId),
                command.FullName ?? Customer,
                command.TotalMoney,
                Status.Completed
            );
        }
    }

    extension(BasketAbandonedIntegrationEvent @event)
    {
        public AbandonedBasketReminder ToAbandonedBasketReminder()
        {
            return new(
                @event.FullName ?? Customer,
                @event.ItemCount,
                @event.TotalQuantity,
                DateTime.SpecifyKind(@event.LastActivityAtUtc, DateTimeKind.Utc)
            );
        }
    }

    extension(WishlistBookPriceDroppedIntegrationEvent @event)
    {
        public PriceDropAlert ToPriceDropAlert()
        {
            return new(
                @event.FullName ?? Customer,
                @event.BookName,
                @event.PreviousPrice,
                @event.NewPrice
            );
        }
    }

    extension(BookRestockedIntegrationEvent @event)
    {
        public BackInStockAlert ToBackInStockAlert()
        {
            return new(@event.FullName ?? Customer, @event.BookName, @event.StockQuantity);
        }
    }
}
