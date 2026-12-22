using BookWorm.Chassis.Data.Repository;
using BookWorm.Chassis.Data.Specification;

namespace BookWorm.Catalog.Domain.AggregatesModel.AuthorAggregate;

public interface IAuthorRepository : IRepository<Author>
{
    /// <summary>
    ///     Adds a new author to the repository.
    /// </summary>
    /// <param name="author">The author entity to add.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The added <see cref="Author" />.</returns>
    Task<Author> AddAsync(Author author, CancellationToken cancellationToken);

    /// <summary>
    ///     Lists authors matching the specified query specification.
    /// </summary>
    /// <param name="spec">The query specification.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>A read-only list of matching authors.</returns>
    Task<IReadOnlyList<Author>> ListAsync(
        ISpecification<Author> spec,
        CancellationToken cancellationToken = default
    );

    /// <summary>
    ///     Marks the specified author for deletion.
    /// </summary>
    /// <param name="author">The author entity to delete.</param>
    void Delete(Author author);

    /// <summary>
    ///     Retrieves an author by its unique identifier.
    /// </summary>
    /// <param name="id">The author identifier.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The <see cref="Author" /> if found; otherwise, <see langword="null" />.</returns>
    Task<Author?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>
    ///     Determines whether any author matches the specified specification.
    /// </summary>
    /// <param name="spec">The query specification.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns><see langword="true" /> if at least one match exists; otherwise, <see langword="false" />.</returns>
    Task<bool> AnyAsync(ISpecification<Author> spec, CancellationToken cancellationToken = default);
}
