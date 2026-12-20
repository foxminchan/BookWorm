using BookWorm.Chassis.Data.Repository;
using BookWorm.Chassis.Data.Specification;
using BookWorm.Chassis.Data.Specification.Evaluators;

namespace BookWorm.Catalog.Infrastructure.Repositories;

internal sealed class CategoryRepository(CatalogDbContext context) : ICategoryRepository
{
    private static SpecificationEvaluator Specification => SpecificationEvaluator.Instance;

    public IUnitOfWork UnitOfWork => context;

    public async Task<Category> AddAsync(
        Category category,
        CancellationToken cancellationToken = default
    )
    {
        await context.Categories.AddAsync(category, cancellationToken);
        return category;
    }

    public async Task<IReadOnlyList<Category>> ListAsync(
        ISpecification<Category> spec,
        CancellationToken cancellationToken = default
    )
    {
        return await Specification
            .GetQuery(context.Categories, spec)
            .ToListAsync(cancellationToken);
    }

    public async Task<Category?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default
    )
    {
        return await context.Categories.FindAsync([CategoryId.From(id)], cancellationToken);
    }

    public void Delete(Category category)
    {
        context.Categories.Remove(category);
    }
}
