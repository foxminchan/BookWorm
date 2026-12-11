using BookWorm.Chassis.Data.Repository;

namespace BookWorm.Catalog.Infrastructure.Repositories;

internal sealed class CategoryRepository(CatalogDbContext context) : ICategoryRepository
{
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
        CancellationToken cancellationToken = default
    )
    {
        return await context
            .Categories.AsNoTracking()
            .OrderBy(c => c.Name)
            .ThenBy(c => c.Id)
            .Take(Pagination.DefaultQueryLimit)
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
