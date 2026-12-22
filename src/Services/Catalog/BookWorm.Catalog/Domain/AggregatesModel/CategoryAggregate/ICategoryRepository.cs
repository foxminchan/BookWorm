using BookWorm.Chassis.Data.Repository;
using BookWorm.Chassis.Data.Specification;

namespace BookWorm.Catalog.Domain.AggregatesModel.CategoryAggregate;

public interface ICategoryRepository : IRepository<Category>
{
    /// <summary>
    ///     Adds a new category to the repository.
    /// </summary>
    /// <param name="category">The category entity to add.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The added <see cref="Category" />.</returns>
    Task<Category> AddAsync(Category category, CancellationToken cancellationToken = default);

    /// <summary>
    ///     Lists categories matching the specified specification.
    /// </summary>
    /// <param name="spec">The query specification.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>A read-only list of matching categories.</returns>
    Task<IReadOnlyList<Category>> ListAsync(
        ISpecification<Category> spec,
        CancellationToken cancellationToken = default
    );

    /// <summary>
    ///     Retrieves a category by its unique identifier.
    /// </summary>
    /// <param name="id">The category identifier.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The <see cref="Category" /> if found; otherwise, <see langword="null" />.</returns>
    Task<Category?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    ///     Marks the specified category for deletion.
    /// </summary>
    /// <param name="category">The category entity to delete.</param>
    void Delete(Category category);
}
