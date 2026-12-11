using BookWorm.Chassis.Data.Repository;
using BookWorm.Chassis.Data.Specification;

namespace BookWorm.Ordering.Domain.AggregatesModel.OrderAggregate;

public sealed record OrderListSummary(OrderId Id, DateTime Date, decimal Total, Status Status);

public interface IOrderRepository : IRepository<Order>
{
    Task<OrderDashboardSummary> GetDashboardAsync(
        DateTime start,
        DateTime end,
        CancellationToken cancellationToken
    );

    Task<Order> AddAsync(Order order, CancellationToken cancellationToken);
    Task<Order?> GetByIdAsync(Guid orderId, CancellationToken cancellationToken);

    Task<Order?> FirstOrDefaultAsync(
        ISpecification<Order> spec,
        CancellationToken cancellationToken
    );

    Task<IReadOnlyList<Order>> ListAsync(
        ISpecification<Order> spec,
        CancellationToken cancellationToken
    );

    Task<IReadOnlyList<OrderListSummary>> ListSummariesAsync(
        ISpecification<Order> spec,
        CancellationToken cancellationToken
    );

    Task<long> CountAsync(ISpecification<Order> spec, CancellationToken cancellationToken);
    Task<bool> AnyAsync(ISpecification<Order> spec, CancellationToken cancellationToken);
    Task<bool> SoftDeleteAsync(Guid orderId, CancellationToken cancellationToken);
    void Delete(Order order);
}
