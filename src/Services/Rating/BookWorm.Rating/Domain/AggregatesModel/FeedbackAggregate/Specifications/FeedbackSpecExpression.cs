using BookWorm.Chassis.Data.Specification.Builders;

namespace BookWorm.Rating.Domain.AggregatesModel.FeedbackAggregate.Specifications;

internal static class FeedbackSpecExpression
{
    extension(ISpecificationBuilder<Feedback> builder)
    {
        public ISpecificationBuilder<Feedback> ApplyOrdering(string? orderBy, bool isDescending)
        {
            var ordered = orderBy switch
            {
                nameof(Feedback.CreatedAt) => isDescending
                    ? builder.OrderByDescending(x => x.CreatedAt)
                    : builder.OrderBy(x => x.CreatedAt),
                _ => isDescending
                    ? builder.OrderByDescending(x => x.Rating)
                    : builder.OrderBy(x => x.Rating),
            };

            return isDescending ? ordered.ThenByDescending(x => x.Id) : ordered.ThenBy(x => x.Id);
        }

        public ISpecificationBuilder<Feedback> ApplyPaging(int pageIndex, int pageSize)
        {
            return builder.Skip((pageIndex - 1) * pageSize).Take(pageSize);
        }
    }
}
