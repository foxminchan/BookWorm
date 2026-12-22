using System.Linq.Expressions;
using BookWorm.Chassis.Data.Specification.Expressions;

namespace BookWorm.Chassis.Data.Specification.Builders;

public static partial class SpecificationBuilderExtensions
{
    extension<TEntity, TPreviousProperty>(
        IIncludeSpecificationBuilder<TEntity, TPreviousProperty> builder
    )
        where TEntity : class
    {
        /// <summary>
        ///     Includes an additional related property following a previously included navigation property.
        /// </summary>
        /// <typeparam name="TProperty">The type of the nested navigation property.</typeparam>
        /// <param name="navigationSelector">Expression selecting the nested navigation property.</param>
        /// <returns>An include builder for further chaining.</returns>
        public IIncludeSpecificationBuilder<TEntity, TProperty> ThenInclude<TProperty>(
            Expression<Func<TPreviousProperty, TProperty>> navigationSelector
        )
        {
            var expr = new IncludeExpression(navigationSelector, typeof(TPreviousProperty));
            builder.Specification.Add(expr);

            var includeBuilder = new IncludeSpecificationBuilder<TEntity, TProperty>(
                builder.Specification
            );
            return includeBuilder;
        }
    }

    extension<TEntity, TPreviousProperty>(
        IIncludeSpecificationBuilder<TEntity, IEnumerable<TPreviousProperty>> builder
    )
        where TEntity : class
    {
        /// <summary>
        ///     Includes an additional related property following a previously included collection navigation property.
        /// </summary>
        /// <typeparam name="TProperty">The type of the nested navigation property.</typeparam>
        /// <param name="navigationSelector">Expression selecting the nested navigation property.</param>
        /// <returns>An include builder for further chaining.</returns>
        public IIncludeSpecificationBuilder<TEntity, TProperty> ThenInclude<TProperty>(
            Expression<Func<TPreviousProperty, TProperty>> navigationSelector
        )
        {
            var expr = new IncludeExpression(
                navigationSelector,
                typeof(IEnumerable<TPreviousProperty>)
            );
            builder.Specification.Add(expr);

            var includeBuilder = new IncludeSpecificationBuilder<TEntity, TProperty>(
                builder.Specification
            );
            return includeBuilder;
        }
    }

    extension<T>(ISpecificationBuilder<T> builder)
        where T : class
    {
        /// <summary>
        ///     Includes a related navigation path specified as a dot-separated string.
        /// </summary>
        /// <param name="includeString">The dot-separated navigation property path.</param>
        /// <returns>The specification builder for chaining.</returns>
        public ISpecificationBuilder<T> Include(string includeString)
        {
            builder.Specification.Add(includeString);
            return builder;
        }

        /// <summary>
        ///     Includes a related navigation property selected by an expression.
        /// </summary>
        /// <typeparam name="TProperty">The type of the navigation property.</typeparam>
        /// <param name="navigationSelector">Expression selecting the navigation property to include.</param>
        /// <returns>An include builder for chaining <c>ThenInclude</c> calls.</returns>
        public IIncludeSpecificationBuilder<T, TProperty> Include<TProperty>(
            Expression<Func<T, TProperty>> navigationSelector
        )
        {
            var expr = new IncludeExpression(navigationSelector);
            builder.Specification.Add(expr);

            var includeBuilder = new IncludeSpecificationBuilder<T, TProperty>(
                builder.Specification
            );
            return includeBuilder;
        }
    }
}
