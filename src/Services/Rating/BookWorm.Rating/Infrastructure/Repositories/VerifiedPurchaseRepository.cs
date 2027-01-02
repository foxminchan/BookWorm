using BookWorm.Chassis.Data.Repository;
using BookWorm.Chassis.Data.Specification.Evaluators;
using BookWorm.Rating.Domain.AggregatesModel.VerifiedPurchaseAggregate.Specifications;

namespace BookWorm.Rating.Infrastructure.Repositories;

internal sealed class VerifiedPurchaseRepository(RatingDbContext context)
    : IVerifiedPurchaseRepository
{
    private static SpecificationEvaluator Specification => SpecificationEvaluator.Instance;

    public IUnitOfWork UnitOfWork => context;

    public async Task<bool> ExistsAsync(
        BookId bookId,
        UserId userId,
        CancellationToken cancellationToken = default
    )
    {
        return await Specification
            .GetQuery(
                context.VerifiedPurchases.WithPartitionKey(bookId),
                new VerifiedPurchaseFilterSpec(userId, bookId)
            )
            .AnyAsync(cancellationToken);
    }

    public async Task<VerifiedPurchase> AddAsync(
        VerifiedPurchase purchase,
        CancellationToken cancellationToken = default
    )
    {
        var entry = await context.VerifiedPurchases.AddAsync(purchase, cancellationToken);
        return entry.Entity;
    }
}
