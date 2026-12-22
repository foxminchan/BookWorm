using BookWorm.Chassis.Data.Repository;
using BookWorm.Chassis.Data.Specification;

namespace BookWorm.Ordering.Domain.AggregatesModel.BuyerAggregate;

public interface IBuyerRepository : IRepository<Buyer>
{
    /// <summary>
    ///     Retrieves a buyer by its unique identifier.
    /// </summary>
    /// <param name="id">The buyer identifier.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The <see cref="Buyer" /> if found; otherwise, <see langword="null" />.</returns>
    Task<Buyer?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    ///     Retrieves a tracked buyer for update by its unique identifier.
    /// </summary>
    /// <param name="id">The buyer identifier.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The tracked <see cref="Buyer" /> if found; otherwise, <see langword="null" />.</returns>
    Task<Buyer?> GetByIdForUpdateAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    ///     Adds a new buyer to the repository.
    /// </summary>
    /// <param name="buyer">The buyer entity to add.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The added <see cref="Buyer" />.</returns>
    Task<Buyer> AddAsync(Buyer buyer, CancellationToken cancellationToken = default);

    /// <summary>
    ///     Lists buyers matching the specified specification.
    /// </summary>
    /// <param name="spec">The query specification.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>A read-only list of matching buyers.</returns>
    Task<IReadOnlyList<Buyer>> ListAsync(
        ISpecification<Buyer> spec,
        CancellationToken cancellationToken = default
    );

    /// <summary>
    ///     Counts the total number of buyers.
    /// </summary>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The total buyer count.</returns>
    Task<long> CountAsync(CancellationToken cancellationToken = default);

    /// <summary>
    ///     Deletes a buyer by its unique identifier.
    /// </summary>
    /// <param name="id">The buyer identifier.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns><see langword="true" /> if a buyer was deleted; otherwise, <see langword="false" />.</returns>
    Task<bool> DeleteByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    ///     Marks the specified buyer for deletion.
    /// </summary>
    /// <param name="buyer">The buyer entity to delete.</param>
    void Delete(Buyer buyer);
}
