namespace BookWorm.Ordering.Domain.AggregatesModel.OrderAggregate;

public sealed record OrderListSummary(OrderId Id, DateTime Date, decimal Total, Status Status);
