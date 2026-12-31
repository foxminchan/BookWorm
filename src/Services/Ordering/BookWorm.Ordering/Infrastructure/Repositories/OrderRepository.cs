using System.Runtime.CompilerServices;
using BookWorm.Chassis.Data.Repository;
using BookWorm.Chassis.Data.Specification;
using BookWorm.Chassis.Data.Specification.Evaluators;
using BookWorm.Ordering.Domain.AggregatesModel.OrderAggregate.Specifications;

namespace BookWorm.Ordering.Infrastructure.Repositories;

internal sealed class OrderRepository(OrderingDbContext context, TimeProvider timeProvider)
    : IOrderRepository
{
    private readonly OrderingDbContext _context = context
        ?? throw new ArgumentNullException(nameof(context));

    private readonly TimeProvider _timeProvider = timeProvider
        ?? throw new ArgumentNullException(nameof(timeProvider));

    private static SpecificationEvaluator Specification => SpecificationEvaluator.Instance;

    public IUnitOfWork UnitOfWork => _context;

    public async Task<Order> AddAsync(Order order, CancellationToken cancellationToken)
    {
        var entry = await _context.Orders.AddAsync(order, cancellationToken);
        return entry.Entity;
    }

    public async Task<Order?> GetByIdAsync(Guid orderId, CancellationToken cancellationToken)
    {
        return await EntityFrameworkQueryableExtensions.FirstOrDefaultAsync(
            Specification.GetQuery(
                _context.Orders.IgnoreAutoIncludes(),
                new OrderFilterSpec(orderId)
            ),
            cancellationToken
        );
    }

    public async Task<Order?> FirstOrDefaultAsync(
        ISpecification<Order> spec,
        CancellationToken cancellationToken
    )
    {
        return await EntityFrameworkQueryableExtensions.FirstOrDefaultAsync(
            Specification.GetQuery(_context.Orders, spec),
            cancellationToken
        );
    }

    public async Task<IReadOnlyList<Order>> ListAsync(
        ISpecification<Order> spec,
        CancellationToken cancellationToken
    )
    {
        return await EntityFrameworkQueryableExtensions.ToListAsync(
            Specification.GetQuery(_context.Orders, spec),
            cancellationToken
        );
    }

    public async Task<IReadOnlyList<OrderListSummary>> ListSummariesAsync(
        ISpecification<Order> spec,
        CancellationToken cancellationToken
    )
    {
        return await EntityFrameworkQueryableExtensions.ToListAsync(
            Specification
                .GetQuery(_context.Orders.IgnoreAutoIncludes().AsNoTracking(), spec)
                .Select(order => new OrderListSummary(
                    order.Id,
                    order.CreatedAt,
                    order.OrderItems.Sum(item => item.Price * item.Quantity),
                    order.Status
                )),
            cancellationToken
        );
    }

    public async IAsyncEnumerable<OrderExportRow> StreamExportAsync(
        ISpecification<Order> spec,
        int maxRows = CsvResults.DefaultMaxExportRows,
        [EnumeratorCancellation] CancellationToken cancellationToken = default
    )
    {
        var query = Specification
            .GetQuery(_context.Orders.IgnoreAutoIncludes().AsNoTracking(), spec)
            .Take(maxRows)
            .Select(order => new
            {
                order.Id,
                order.CreatedAt,
                order.Status,
                Total = order.OrderItems.Sum(item => item.Price * item.Quantity),
            });

        await foreach (var row in query.AsAsyncEnumerable().WithCancellation(cancellationToken))
        {
            yield return new OrderExportRow(
                (Guid)row.Id,
                row.CreatedAt,
                row.Status.ToString(),
                row.Total
            );
        }
    }

    public async Task<long> CountAsync(
        ISpecification<Order> spec,
        CancellationToken cancellationToken
    )
    {
        return await EntityFrameworkQueryableExtensions.LongCountAsync(
            Specification.GetQuery(_context.Orders.IgnoreAutoIncludes().AsNoTracking(), spec, true),
            cancellationToken
        );
    }

    public async Task<bool> AnyAsync(
        ISpecification<Order> spec,
        CancellationToken cancellationToken
    )
    {
        return await EntityFrameworkQueryableExtensions.AnyAsync(
            Specification.GetQuery(_context.Orders.IgnoreAutoIncludes().AsNoTracking(), spec, true),
            cancellationToken
        );
    }

    public async Task<bool> SoftDeleteAsync(Guid orderId, CancellationToken cancellationToken)
    {
        var typedOrderId = OrderId.From(orderId);
        var utcNow = _timeProvider.GetUtcNow().UtcDateTime;
        var affectedRows = await _context
            .Orders.Where(o => o.Id == typedOrderId)
            .ExecuteUpdateAsync(
                setters =>
                    setters
                        .SetProperty(o => o.IsDeleted, true)
                        .SetProperty(o => o.LastModifiedAt, utcNow),
                cancellationToken
            );

        return affectedRows > 0;
    }

    public void Delete(Order order)
    {
        _context.Orders.Remove(order);
    }

    public async Task<OrderDashboardSummary> GetDashboardAsync(
        DateTime start,
        DateTime end,
        CancellationToken cancellationToken
    )
    {
        var totals = await EntityFrameworkQueryableExtensions.FirstOrDefaultAsync(
            GetDashboardOrders(new OrderFilterSpec())
                .GroupBy(_ => 1)
                .Select(group => new
                {
                    TotalOrders = group.LongCount(),
                    CompletedRevenue = group.Sum(order =>
                        order.Status == Status.Completed ? order.Total : 0m
                    ),
                }),
            cancellationToken
        );
        var totalOrders = totals?.TotalOrders ?? 0L;
        var completedRevenue = totals?.CompletedRevenue ?? 0m;

        var dailyOrders = await EntityFrameworkQueryableExtensions.ToListAsync(
            GetDashboardOrders(new OrderDateRangeSpec(start, end))
                .GroupBy(order => order.CreatedAt.Date)
                .Select(group => new DailyOrderSummary(
                    DateOnly.FromDateTime(group.Key),
                    group.LongCount(),
                    group.Sum(order => order.Status == Status.Completed ? order.Total : 0)
                )),
            cancellationToken
        );

        var recentOrders = await EntityFrameworkQueryableExtensions.ToListAsync(
            GetDashboardOrders(new RecentOrdersSpec(5))
                .Select(order => new RecentOrderSummary(
                    order.Id,
                    order.CreatedAt,
                    order.Total,
                    order.Status
                )),
            cancellationToken
        );

        return new(totalOrders, completedRevenue, dailyOrders, recentOrders);
    }

    private IQueryable<DashboardOrder> GetDashboardOrders(ISpecification<Order> spec)
    {
        return Specification
            .GetQuery(_context.Orders.IgnoreAutoIncludes(), spec)
            .Select(order => new DashboardOrder
            {
                Id = order.Id,
                CreatedAt = order.CreatedAt,
                Status = order.Status,
                Total = order.OrderItems.Sum(item => item.Price * item.Quantity),
            });
    }
}
