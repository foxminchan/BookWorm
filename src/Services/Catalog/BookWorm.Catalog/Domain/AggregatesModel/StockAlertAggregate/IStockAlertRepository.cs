using BookWorm.Chassis.Data.Repository;
using BookWorm.Chassis.Data.Specification;

namespace BookWorm.Catalog.Domain.AggregatesModel.StockAlertAggregate;

public interface IStockAlertRepository : IRepository<StockAlert>
{
    /// <summary>
    ///     Adds a new stock alert subscription to the repository.
    /// </summary>
    /// <param name="alert">The stock alert entity to add.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The added <see cref="StockAlert" />.</returns>
    Task<StockAlert> AddAsync(StockAlert alert, CancellationToken cancellationToken = default);

    /// <summary>
    ///     Retrieves the first stock alert matching the specified specification, or <see langword="null" /> if none exist.
    /// </summary>
    /// <param name="spec">The query specification.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The matching <see cref="StockAlert" /> if found; otherwise, <see langword="null" />.</returns>
    Task<StockAlert?> FirstOrDefaultAsync(
        ISpecification<StockAlert> spec,
        CancellationToken cancellationToken = default
    );

    /// <summary>
    ///     Lists stock alerts matching the specified specification.
    /// </summary>
    /// <param name="spec">The query specification.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>A read-only list of matching <see cref="StockAlert" /> records.</returns>
    Task<IReadOnlyList<StockAlert>> ListAsync(
        ISpecification<StockAlert> spec,
        CancellationToken cancellationToken = default
    );

    /// <summary>
    ///     Removes a stock alert subscription from the repository.
    /// </summary>
    /// <param name="alert">The stock alert entity to remove.</param>
    void Remove(StockAlert alert);
}
