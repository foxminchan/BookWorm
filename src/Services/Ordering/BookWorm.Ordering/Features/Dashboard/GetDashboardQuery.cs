using ZiggyCreatures.Caching.Fusion;

namespace BookWorm.Ordering.Features.Dashboard;

internal sealed record GetDashboardQuery : IQuery<DashboardDto>;

internal sealed class GetDashboardHandler(
    IOrderRepository orderRepository,
    IBuyerRepository buyerRepository,
    IFusionCache cache,
    IBookService bookService
) : IQueryHandler<GetDashboardQuery, DashboardDto>
{
    public async ValueTask<DashboardDto> Handle(
        GetDashboardQuery request,
        CancellationToken cancellationToken
    )
    {
        return await cache.GetOrSetAsync(
            OrderingCacheKeys.Dashboard,
            async ct =>
            {
                var catalogTask = bookService.GetDashboardAsync(ct);
                var now = DateTimeOffset.UtcNow;
                var today = DateOnly.FromDateTime(now.UtcDateTime);
                var start = today.AddDays(-6).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
                var end = today.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
                var dbTask = LoadDatabaseMetricsAsync(
                    orderRepository,
                    buyerRepository,
                    start,
                    end,
                    ct
                );
                await Task.WhenAll(catalogTask, dbTask);
                var catalog = await catalogTask;
                var (orders, totalCustomers) = await dbTask;

                return new DashboardDto(
                    orders.TotalOrders,
                    orders.CompletedRevenue,
                    totalCustomers,
                    catalog.TotalBooks,
                    FillDailyOrders(today, orders.DailyOrders),
                    [
                        .. catalog.Categories.Select(category => new CategoryCountDto(
                            category.Name,
                            category.Value
                        )),
                    ],
                    [
                        .. orders.RecentOrders.Select(order => new RecentOrderDto(
                            (Guid)order.Id,
                            new(DateTime.SpecifyKind(order.CreatedAt, DateTimeKind.Utc)),
                            order.Total,
                            order.Status.ToString()
                        )),
                    ],
                    now
                );
            },
            new FusionCacheEntryOptions { Duration = TimeSpan.FromSeconds(15) },
            cancellationToken
        );
    }

    private static async Task<(
        OrderDashboardSummary Orders,
        long TotalCustomers
    )> LoadDatabaseMetricsAsync(
        IOrderRepository orderRepository,
        IBuyerRepository buyerRepository,
        DateTime start,
        DateTime end,
        CancellationToken ct
    )
    {
        var orders = await orderRepository.GetDashboardAsync(start, end, ct);
        var totalCustomers = await buyerRepository.CountAsync(ct);
        return (orders, totalCustomers);
    }

    private static IReadOnlyList<DailyOrdersDto> FillDailyOrders(
        DateOnly today,
        IReadOnlyList<DailyOrderSummary> dailyOrders
    )
    {
        var byDate = dailyOrders.ToDictionary(day => day.Date);
        return
        [
            .. Enumerable
                .Range(-6, 7)
                .Select(offset =>
                {
                    var date = today.AddDays(offset);
                    return byDate.TryGetValue(date, out var day)
                        ? new(day.Date, day.Orders, day.Revenue)
                        : new DailyOrdersDto(date, 0, 0);
                }),
        ];
    }
}
