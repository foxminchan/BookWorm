using System.Linq.Expressions;
using BookWorm.Chassis.Data.Specification.Expressions;

namespace BookWorm.Chassis.Data.Specification.Builders;

public static partial class SpecificationBuilderExtensions
{
    extension<T>(ISpecificationBuilder<T> builder)
        where T : class
    {
        /// <summary>
        ///     Adds a SQL <c>LIKE</c> search expression for the specified string property.
        /// </summary>
        /// <param name="keySelector">Expression selecting the string property to search.</param>
        /// <param name="pattern">The <c>LIKE</c> pattern to match.</param>
        /// <param name="group">The OR-group identifier used when combining multiple search clauses.</param>
        /// <returns>The specification builder for chaining.</returns>
        public ISpecificationBuilder<T> Search(
            Expression<Func<T, string?>> keySelector,
            string pattern,
            int group = 1
        )
        {
            var expr = new SearchExpression<T>(keySelector, pattern, group);
            builder.Specification.Add(expr);
            return builder;
        }
    }
}
