namespace BookWorm.Chassis.Data.Specification.Builders;

public static partial class SpecificationBuilderExtensions
{
    extension<T>(ISpecificationBuilder<T> builder)
        where T : class
    {
        /// <summary>
        ///     Configures the number of rows to skip before returning results.
        /// </summary>
        /// <param name="skip">The number of rows to bypass.</param>
        /// <returns>The specification builder for chaining.</returns>
        public ISpecificationBuilder<T> Skip(int skip)
        {
            builder.Specification.Skip = skip;

            return builder;
        }

        /// <summary>
        ///     Configures the maximum number of rows to return.
        /// </summary>
        /// <param name="take">The maximum number of rows to include in the result.</param>
        /// <returns>The specification builder for chaining.</returns>
        public ISpecificationBuilder<T> Take(int take)
        {
            builder.Specification.Take = take;

            return builder;
        }
    }
}
