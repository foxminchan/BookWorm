using BookWorm.Chassis.Data.Repository;
using BookWorm.Chassis.Data.Specification;

namespace BookWorm.Ordering.Domain.AggregatesModel.OrderAggregate;

public interface IOrderRepository : IRepository<Order>
{
    /// <summary>
    ///     Computes aggregated order dashboard metrics for the specified UTC date range.
    /// </summary>
    /// <param name="start">The inclusive start timestamp.</param>
    /// <param name="end">The exclusive end timestamp.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The computed <see cref="OrderDashboardSummary" />.</returns>
    Task<OrderDashboardSummary> GetDashboardAsync(
        DateTime start,
        DateTime end,
        CancellationToken cancellationToken
    );

    /// <summary>
    ///     Adds a new order to the repository.
    /// </summary>
    /// <param name="order">The order entity to add.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The added <see cref="Order" />.</returns>
    Task<Order> AddAsync(Order order, CancellationToken cancellationToken);

    /// <summary>
    ///     Retrieves an order by its unique identifier.
    /// </summary>
    /// <param name="orderId">The order identifier.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The <see cref="Order" /> if found; otherwise, <see langword="null" />.</returns>
    Task<Order?> GetByIdAsync(Guid orderId, CancellationToken cancellationToken);

    /// <summary>
    ///     Returns the first order matching the specified specification, or <see langword="null" /> if none match.
    /// </summary>
    /// <param name="spec">The query specification.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The first matching <see cref="Order" />, or <see langword="null" />.</returns>
    Task<Order?> FirstOrDefaultAsync(
        ISpecification<Order> spec,
        CancellationToken cancellationToken
    );

    /// <summary>
    ///     Lists orders matching the specified specification.
    /// </summary>
    /// <param name="spec">The query specification.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>A read-only list of matching orders.</returns>
    Task<IReadOnlyList<Order>> ListAsync(
        ISpecification<Order> spec,
        CancellationToken cancellationToken
    );

    /// <summary>
    ///     Lists projected order summaries matching the specified specification.
    /// </summary>
    /// <param name="spec">The query specification.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>A read-only list of matching order summaries.</returns>
    Task<IReadOnlyList<OrderListSummary>> ListSummariesAsync(
        ISpecification<Order> spec,
        CancellationToken cancellationToken
    );

    /// <summary>
    ///     Streams projected order export rows matching the specified specification.
    /// </summary>
    /// <param name="spec">The query specification.</param>
    /// <param name="maxRows">The maximum number of rows to stream.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>An asynchronous sequence of matching <see cref="OrderExportRow" /> records.</returns>
    IAsyncEnumerable<OrderExportRow> StreamExportAsync(
        ISpecification<Order> spec,
        int maxRows = CsvResults.DefaultMaxExportRows,
        CancellationToken cancellationToken = default
    );

    /// <summary>
    ///     Counts orders matching the specified specification.
    /// </summary>
    /// <param name="spec">The query specification.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The total number of matching orders.</returns>
    Task<long> CountAsync(ISpecification<Order> spec, CancellationToken cancellationToken);

    /// <summary>
    ///     Determines whether any order matches the specified specification.
    /// </summary>
    /// <param name="spec">The query specification.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns><see langword="true" /> if at least one match exists; otherwise, <see langword="false" />.</returns>
    Task<bool> AnyAsync(ISpecification<Order> spec, CancellationToken cancellationToken);

    /// <summary>
    ///     Soft-deletes an order by its unique identifier.
    /// </summary>
    /// <param name="orderId">The order identifier.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns><see langword="true" /> if the order was found and soft-deleted; otherwise, <see langword="false" />.</returns>
    Task<bool> SoftDeleteAsync(Guid orderId, CancellationToken cancellationToken);

    /// <summary>
    ///     Marks the specified order for deletion.
    /// </summary>
    /// <param name="order">The order entity to delete.</param>
    void Delete(Order order);
}
