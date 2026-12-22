using System.Linq.Expressions;
using BookWorm.Chassis.Data.Specification.Expressions;

namespace BookWorm.Chassis.Data.Specification.Builders;

public static partial class SpecificationBuilderExtensions
{
    extension<T>(ISpecificationBuilder<T> builder)
        where T : class
    {
        /// <summary>
        ///     Adds a filter predicate to the specification.
        /// </summary>
        /// <param name="predicate">The filter expression to apply.</param>
        /// <returns>The specification builder for chaining.</returns>
        public ISpecificationBuilder<T> Where(Expression<Func<T, bool>> predicate)
        {
            var expr = new WhereExpression<T>(predicate);
            builder.Specification.Add(expr);
            return builder;
        }
    }
}
