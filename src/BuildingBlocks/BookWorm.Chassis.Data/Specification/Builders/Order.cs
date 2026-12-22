using System.Linq.Expressions;
using BookWorm.Chassis.Data.Specification.Expressions;

namespace BookWorm.Chassis.Data.Specification.Builders;

public static partial class SpecificationBuilderExtensions
{
    extension<T>(ISpecificationBuilder<T> builder)
        where T : class
    {
        /// <summary>
        ///     Orders query results in ascending order by the specified key selector.
        /// </summary>
        /// <param name="keySelector">Expression selecting the sort key.</param>
        /// <returns>The specification builder for chaining.</returns>
        public ISpecificationBuilder<T> OrderBy(Expression<Func<T, object?>> keySelector)
        {
            var expr = new OrderExpression<T>(keySelector, OrderType.OrderBy);
            builder.Specification.Add(expr);
            return builder;
        }

        /// <summary>
        ///     Orders query results in descending order by the specified key selector.
        /// </summary>
        /// <param name="keySelector">Expression selecting the sort key.</param>
        /// <returns>The specification builder for chaining.</returns>
        public ISpecificationBuilder<T> OrderByDescending(Expression<Func<T, object?>> keySelector)
        {
            var expr = new OrderExpression<T>(keySelector, OrderType.OrderByDescending);
            builder.Specification.Add(expr);
            return builder;
        }

        /// <summary>
        ///     Performs a subsequent ascending ordering on query results by the specified key selector.
        /// </summary>
        /// <param name="keySelector">Expression selecting the secondary sort key.</param>
        /// <returns>The specification builder for chaining.</returns>
        public ISpecificationBuilder<T> ThenBy(Expression<Func<T, object?>> keySelector)
        {
            var expr = new OrderExpression<T>(keySelector, OrderType.ThenBy);
            builder.Specification.Add(expr);
            return builder;
        }

        /// <summary>
        ///     Performs a subsequent descending ordering on query results by the specified key selector.
        /// </summary>
        /// <param name="keySelector">Expression selecting the secondary sort key.</param>
        /// <returns>The specification builder for chaining.</returns>
        public ISpecificationBuilder<T> ThenByDescending(Expression<Func<T, object?>> keySelector)
        {
            var expr = new OrderExpression<T>(keySelector, OrderType.ThenByDescending);
            builder.Specification.Add(expr);
            return builder;
        }
    }
}
