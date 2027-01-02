using BookWorm.Chassis.Data.Specification;
using BookWorm.Chassis.Data.Specification.Builders;

namespace BookWorm.Catalog.Domain.AggregatesModel.StockAlertAggregate.Specifications;

internal sealed class StockAlertFilterSpec : Specification<StockAlert>
{
    public StockAlertFilterSpec(BookId bookId, string userId)
    {
        Query.AsTracking().Where(x => x.BookId == bookId && x.UserId == userId);
    }

    public StockAlertFilterSpec(BookId bookId)
    {
        Query.AsTracking().Where(x => x.BookId == bookId && x.NotifiedAt == null);
    }
}
