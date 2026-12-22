using BookWorm.Chassis.Data.Specification.Builders;

namespace BookWorm.Ordering.Domain.AggregatesModel.OrderAggregate.Specifications;

public static class OrderSpecExpression
{
    extension(ISpecificationBuilder<Order> builder)
    {
        /// <summary>
        ///     Applies 1-based pagination to the order specification.
        /// </summary>
        /// <param name="pageIndex">The 1-based page index.</param>
        /// <param name="pageSize">The maximum number of items per page.</param>
        public void ApplyPaging(int pageIndex, int pageSize)
        {
            builder.Skip((pageIndex - 1) * pageSize).Take(pageSize);
        }
    }
}
