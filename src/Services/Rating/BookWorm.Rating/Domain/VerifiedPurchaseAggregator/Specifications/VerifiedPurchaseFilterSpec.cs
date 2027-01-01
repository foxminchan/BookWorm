using BookWorm.Chassis.Data.Specification;
using BookWorm.Chassis.Data.Specification.Builders;

namespace BookWorm.Rating.Domain.VerifiedPurchaseAggregator.Specifications;

internal sealed class VerifiedPurchaseFilterSpec : Specification<VerifiedPurchase>
{
    public VerifiedPurchaseFilterSpec(UserId userId, BookId bookId)
    {
        var id = VerifiedPurchase.CreateId(userId, bookId);
        Query.AsNoTracking().Where(p => p.Id == id);
    }
}
