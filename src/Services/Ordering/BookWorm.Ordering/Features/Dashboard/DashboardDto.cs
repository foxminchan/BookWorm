namespace BookWorm.Ordering.Features.Dashboard;

internal static class DashboardConstants
{
    public const string Tag = nameof(Dashboard);
    public const string Route = "/dashboard";
    public const string StreamRoute = "/dashboard/stream";
}

internal sealed record DashboardDto(
    long TotalOrders,
    decimal TotalRevenue,
    long TotalCustomers,
    long TotalBooks,
    IReadOnlyList<DailyOrdersDto> DailyOrders,
    IReadOnlyList<CategoryCountDto> Categories,
    IReadOnlyList<RecentOrderDto> RecentOrders,
    DateTimeOffset UpdatedAt
);

internal sealed record DailyOrdersDto(DateOnly Date, long Orders, decimal Revenue);

internal sealed record RecentOrderDto(Guid Id, DateTimeOffset Date, decimal Total, string Status);

internal sealed record CategoryCountDto(string Name, long Value);
