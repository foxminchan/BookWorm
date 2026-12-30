using BookWorm.Chassis.Data.Repository;
using BookWorm.Chassis.Data.Specification;
using BookWorm.Chassis.Data.Specification.Evaluators;
using BookWorm.Ordering.WebHooks.Domain.AggregatesModel.DeliveryAggregate.Specifications;

namespace BookWorm.Ordering.WebHooks.Infrastructure.Repositories;

internal sealed class WebhookDeliveryRepository(WebHooksDbContext context)
    : IWebhookDeliveryRepository
{
    private readonly WebHooksDbContext _context = context
        ?? throw new ArgumentNullException(nameof(context));

    private static SpecificationEvaluator Specification => SpecificationEvaluator.Instance;

    public IUnitOfWork UnitOfWork => _context;

    public async Task<WebhookDelivery?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default
    )
    {
        return await Specification
            .GetQuery(
                _context.Deliveries,
                new WebhookDeliveryFilterSpec(WebhookDeliveryId.From(id))
            )
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<WebhookDelivery?> GetByIdForUpdateAsync(
        Guid id,
        CancellationToken cancellationToken = default
    )
    {
        return await Specification
            .GetQuery(
                _context.Deliveries,
                new WebhookDeliveryFilterSpec(WebhookDeliveryId.From(id), true)
            )
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<bool> ExistsAsync(
        WebhookSubscriptionId subscriptionId,
        string eventId,
        CancellationToken cancellationToken = default
    )
    {
        return await _context
            .Deliveries.AsNoTracking()
            .AnyAsync(
                d => d.SubscriptionId == subscriptionId && d.EventId == eventId,
                cancellationToken
            );
    }

    public async Task<HashSet<WebhookSubscriptionId>> GetExistingSubscriptionIdsAsync(
        IReadOnlyCollection<WebhookSubscriptionId> subscriptionIds,
        string eventId,
        CancellationToken cancellationToken = default
    )
    {
        if (subscriptionIds.Count == 0)
        {
            return [];
        }

        var existing = await _context
            .Deliveries.AsNoTracking()
            .Where(d => d.EventId == eventId && subscriptionIds.Contains(d.SubscriptionId))
            .Select(d => d.SubscriptionId)
            .ToListAsync(cancellationToken);

        return [.. existing];
    }

    public async Task<WebhookDelivery> AddAsync(
        WebhookDelivery delivery,
        CancellationToken cancellationToken = default
    )
    {
        var entry = await _context.Deliveries.AddAsync(delivery, cancellationToken);
        return entry.Entity;
    }

    public async Task<IReadOnlyList<WebhookDelivery>> ListAsync(
        ISpecification<WebhookDelivery> spec,
        CancellationToken cancellationToken = default
    )
    {
        return await Specification
            .GetQuery(_context.Deliveries, spec)
            .ToListAsync(cancellationToken);
    }

    public async Task<long> CountAsync(
        WebhookSubscriptionId subscriptionId,
        WebhookDeliveryStatus? status = null,
        CancellationToken cancellationToken = default
    )
    {
        var query = _context
            .Deliveries.AsNoTracking()
            .Where(d => d.SubscriptionId == subscriptionId);

        if (status is not null)
        {
            query = query.Where(d => d.Status == status.Value);
        }

        return await query.LongCountAsync(cancellationToken);
    }
}
