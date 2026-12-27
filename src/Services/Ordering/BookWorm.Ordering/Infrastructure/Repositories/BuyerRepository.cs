using BookWorm.Chassis.Data.Repository;
using BookWorm.Chassis.Data.Specification;
using BookWorm.Chassis.Data.Specification.Evaluators;
using BookWorm.Ordering.Domain.AggregatesModel.BuyerAggregate.Specifications;

namespace BookWorm.Ordering.Infrastructure.Repositories;

internal sealed class BuyerRepository(OrderingDbContext context) : IBuyerRepository
{
    private readonly OrderingDbContext _context = context
        ?? throw new ArgumentNullException(nameof(context));

    private static SpecificationEvaluator Specification => SpecificationEvaluator.Instance;

    public IUnitOfWork UnitOfWork => _context;

    public async Task<Buyer?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await EntityFrameworkQueryableExtensions.FirstOrDefaultAsync(
            Specification.GetQuery(_context.Buyers, new BuyerFilterSpec(BuyerId.From(id))),
            cancellationToken
        );
    }

    public async Task<Buyer?> GetByIdForUpdateAsync(
        Guid id,
        CancellationToken cancellationToken = default
    )
    {
        return await EntityFrameworkQueryableExtensions.FirstOrDefaultAsync(
            Specification.GetQuery(
                _context.Buyers,
                new BuyerFilterSpec(BuyerId.From(id), asTracking: true)
            ),
            cancellationToken
        );
    }

    public async Task<Buyer> AddAsync(Buyer buyer, CancellationToken cancellationToken = default)
    {
        var entry = await _context.Buyers.AddAsync(buyer, cancellationToken);
        return entry.Entity;
    }

    public async Task<IReadOnlyList<Buyer>> ListAsync(
        ISpecification<Buyer> spec,
        CancellationToken cancellationToken = default
    )
    {
        return await EntityFrameworkQueryableExtensions.ToListAsync(
            Specification.GetQuery(_context.Buyers, spec),
            cancellationToken
        );
    }

    public async Task<long> CountAsync(CancellationToken cancellationToken = default)
    {
        return await EntityFrameworkQueryableExtensions.LongCountAsync(
            _context.Buyers.AsNoTracking(),
            cancellationToken
        );
    }

    public async Task<bool> DeleteByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var buyerId = BuyerId.From(id);
        var affectedRows = await _context
            .Buyers.Where(b => b.Id == buyerId)
            .ExecuteDeleteAsync(cancellationToken);

        return affectedRows > 0;
    }

    public void Delete(Buyer buyer)
    {
        _context.Buyers.Remove(buyer);
    }
}
