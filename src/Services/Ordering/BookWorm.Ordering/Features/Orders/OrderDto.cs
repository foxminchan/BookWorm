namespace BookWorm.Ordering.Features.Orders;

internal static class OrderConstants
{
    public const string Tag = nameof(Order);
    public const string Route = "/orders";
    public const string ExportRoute = "/orders/export";
    public const string ItemRoute = "/orders/{id}";
    public const string CancelRoute = "/orders/{orderId}/cancel";
    public const string CompleteRoute = "/orders/{orderId}/complete";
    public const string HistoryRoute = "/orders/{id}/history";
    public const string SummaryRoute = "/orders/{id}/summary";
    public const string SummaryStreamRoute = "/orders/{id}/summary/stream";
}

internal sealed record OrderDto(OrderId Id, DateTime Date, decimal Total, Status Status);

internal sealed record OrderDetailDto(
    OrderId Id,
    DateTime Date,
    decimal Total,
    Status Status,
    IReadOnlyList<OrderItemDto> Items
);

internal sealed record OrderItemDto(Guid Id, int Quantity, decimal Price, string? Name = null);
