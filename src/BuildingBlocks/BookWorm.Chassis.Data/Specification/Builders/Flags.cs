namespace BookWorm.Chassis.Data.Specification.Builders;

public static partial class SpecificationBuilderExtensions
{
    extension<T>(ISpecificationBuilder<T> builder)
        where T : class
    {
        /// <summary>
        ///     Configures the query to execute without change tracking.
        /// </summary>
        /// <returns>The specification builder for chaining.</returns>
        public ISpecificationBuilder<T> AsNoTracking()
        {
            builder.Specification.AsNoTracking = true;
            builder.Specification.AsTracking = false;
            return builder;
        }

        /// <summary>
        ///     Configures the query to execute with change tracking enabled.
        /// </summary>
        /// <returns>The specification builder for chaining.</returns>
        public ISpecificationBuilder<T> AsTracking()
        {
            builder.Specification.AsTracking = true;
            builder.Specification.AsNoTracking = false;
            return builder;
        }

        /// <summary>
        ///     Configures the query to split collection includes into separate SQL queries.
        /// </summary>
        /// <returns>The specification builder for chaining.</returns>
        public ISpecificationBuilder<T> AsSplitQuery()
        {
            builder.Specification.AsSplitQuery = true;
            return builder;
        }

        /// <summary>
        ///     Configures the query to bypass global EF Core query filters.
        /// </summary>
        /// <returns>The specification builder for chaining.</returns>
        public ISpecificationBuilder<T> IgnoreQueryFilters()
        {
            builder.Specification.IgnoreQueryFilters = true;
            return builder;
        }
    }
}
