namespace BookWorm.Ordering.Features.Orders;

internal sealed record OrderDto(OrderId Id, DateTime Date, decimal Total, Status Status);

internal sealed record OrderDetailDto(
    OrderId Id,
    DateTime Date,
    decimal Total,
    Status Status,
    IReadOnlyList<OrderItemDto> Items
);

internal sealed record OrderItemDto(Guid Id, int Quantity, decimal Price, string? Name = null);
