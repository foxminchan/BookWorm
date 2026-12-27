using BookWorm.Chassis.Data.Repository;
using BookWorm.Chassis.Data.Specification;
using BookWorm.Chassis.Data.Specification.Evaluators;

namespace BookWorm.Catalog.Infrastructure.Repositories;

internal sealed class StockAlertRepository(CatalogDbContext context) : IStockAlertRepository
{
    private static SpecificationEvaluator Specification => SpecificationEvaluator.Instance;

    public IUnitOfWork UnitOfWork => context;

    public async Task<StockAlert> AddAsync(
        StockAlert alert,
        CancellationToken cancellationToken = default
    )
    {
        var entry = await context.StockAlerts.AddAsync(alert, cancellationToken);
        return entry.Entity;
    }

    public async Task<StockAlert?> FirstOrDefaultAsync(
        ISpecification<StockAlert> spec,
        CancellationToken cancellationToken = default
    )
    {
        return await Specification
            .GetQuery(context.StockAlerts, spec)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<StockAlert>> ListAsync(
        ISpecification<StockAlert> spec,
        CancellationToken cancellationToken = default
    )
    {
        return await Specification
            .GetQuery(context.StockAlerts, spec)
            .ToListAsync(cancellationToken);
    }

    public void Remove(StockAlert alert)
    {
        context.StockAlerts.Remove(alert);
    }
}
