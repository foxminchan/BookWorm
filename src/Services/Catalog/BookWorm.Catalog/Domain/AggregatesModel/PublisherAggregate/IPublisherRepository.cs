using BookWorm.Chassis.Data.Repository;
using BookWorm.Chassis.Data.Specification;

namespace BookWorm.Catalog.Domain.AggregatesModel.PublisherAggregate;

public interface IPublisherRepository : IRepository<Publisher>
{
    Task<Publisher> AddAsync(Publisher publisher, CancellationToken cancellationToken);

    Task<IReadOnlyList<Publisher>> ListAsync(
        ISpecification<Publisher> spec,
        CancellationToken cancellationToken = default
    );

    Task<Publisher?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    void Delete(Publisher publisher);
}
