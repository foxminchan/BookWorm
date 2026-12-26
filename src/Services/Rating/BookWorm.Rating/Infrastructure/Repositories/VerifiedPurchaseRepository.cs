using BookWorm.Chassis.Data.Repository;

namespace BookWorm.Rating.Infrastructure.Repositories;

internal sealed class VerifiedPurchaseRepository(RatingDbContext context)
    : IVerifiedPurchaseRepository
{
    public IUnitOfWork UnitOfWork => context;

    public async Task<bool> ExistsAsync(
        BookId bookId,
        UserId userId,
        CancellationToken cancellationToken = default
    )
    {
        var id = VerifiedPurchase.CreateId(userId, bookId);

        return await context
            .VerifiedPurchases.AsNoTracking()
            .WithPartitionKey(bookId)
            .AnyAsync(p => p.Id == id, cancellationToken);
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
