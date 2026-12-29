using BookWorm.Chassis.Data.Repository;
using BookWorm.Chassis.Data.Specification;
using BookWorm.Chassis.Data.Specification.Evaluators;
using BookWorm.Ordering.WebHooks.Domain.AggregatesModel.SubscriptionAggregate.Specifications;

namespace BookWorm.Ordering.WebHooks.Infrastructure.Repositories;

internal sealed class WebhookSubscriptionRepository(WebHooksDbContext context)
    : IWebhookSubscriptionRepository
{
    private readonly WebHooksDbContext _context = context
        ?? throw new ArgumentNullException(nameof(context));

    private static SpecificationEvaluator Specification => SpecificationEvaluator.Instance;

    public IUnitOfWork UnitOfWork => _context;

    public async Task<WebhookSubscription?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default
    )
    {
        return await Specification
            .GetQuery(
                _context.Subscriptions,
                new WebhookSubscriptionFilterSpec(WebhookSubscriptionId.From(id))
            )
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<WebhookSubscription?> GetByIdForUpdateAsync(
        Guid id,
        CancellationToken cancellationToken = default
    )
    {
        return await Specification
            .GetQuery(
                _context.Subscriptions,
                new WebhookSubscriptionFilterSpec(WebhookSubscriptionId.From(id), true)
            )
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<WebhookSubscription> AddAsync(
        WebhookSubscription subscription,
        CancellationToken cancellationToken = default
    )
    {
        var entry = await _context.Subscriptions.AddAsync(subscription, cancellationToken);
        return entry.Entity;
    }

    public async Task<IReadOnlyList<WebhookSubscription>> ListAsync(
        ISpecification<WebhookSubscription> spec,
        CancellationToken cancellationToken = default
    )
    {
        return await Specification
            .GetQuery(_context.Subscriptions, spec)
            .ToListAsync(cancellationToken);
    }

    public async Task<long> CountAsync(CancellationToken cancellationToken = default)
    {
        return await _context.Subscriptions.AsNoTracking().LongCountAsync(cancellationToken);
    }

    public async Task<bool> DeleteByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var subscriptionId = WebhookSubscriptionId.From(id);
        var affectedRows = await _context
            .Subscriptions.Where(s => s.Id == subscriptionId)
            .ExecuteDeleteAsync(cancellationToken);

        return affectedRows > 0;
    }
}
