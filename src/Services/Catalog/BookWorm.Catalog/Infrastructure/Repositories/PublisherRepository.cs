using BookWorm.Chassis.Data.Repository;
using BookWorm.Chassis.Data.Specification;
using BookWorm.Chassis.Data.Specification.Evaluators;

namespace BookWorm.Catalog.Infrastructure.Repositories;

internal sealed class PublisherRepository(CatalogDbContext context) : IPublisherRepository
{
    private static SpecificationEvaluator Specification => SpecificationEvaluator.Instance;

    public IUnitOfWork UnitOfWork => context;

    public async Task<Publisher> AddAsync(Publisher publisher, CancellationToken cancellationToken)
    {
        var result = await context.Publishers.AddAsync(publisher, cancellationToken);

        return result.Entity;
    }

    public async Task<IReadOnlyList<Publisher>> ListAsync(
        ISpecification<Publisher> spec,
        CancellationToken cancellationToken = default
    )
    {
        return await Specification
            .GetQuery(context.Publishers, spec)
            .ToListAsync(cancellationToken);
    }

    public async Task<Publisher?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        return await context.Publishers.FindAsync([PublisherId.From(id)], cancellationToken);
    }

    public void Delete(Publisher publisher)
    {
        context.Publishers.Remove(publisher);
    }
}
