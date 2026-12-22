using BookWorm.Chassis.Data.Repository;
using BookWorm.Chassis.Data.Specification;

namespace BookWorm.Catalog.Domain.AggregatesModel.PublisherAggregate;

public interface IPublisherRepository : IRepository<Publisher>
{
    /// <summary>
    ///     Adds a new publisher to the repository.
    /// </summary>
    /// <param name="publisher">The publisher entity to add.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The added <see cref="Publisher" />.</returns>
    Task<Publisher> AddAsync(Publisher publisher, CancellationToken cancellationToken);

    /// <summary>
    ///     Lists publishers matching the specified specification.
    /// </summary>
    /// <param name="spec">The query specification.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>A read-only list of matching publishers.</returns>
    Task<IReadOnlyList<Publisher>> ListAsync(
        ISpecification<Publisher> spec,
        CancellationToken cancellationToken = default
    );

    /// <summary>
    ///     Retrieves a publisher by its unique identifier.
    /// </summary>
    /// <param name="id">The publisher identifier.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The <see cref="Publisher" /> if found; otherwise, <see langword="null" />.</returns>
    Task<Publisher?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>
    ///     Marks the specified publisher for deletion.
    /// </summary>
    /// <param name="publisher">The publisher entity to delete.</param>
    void Delete(Publisher publisher);
}
