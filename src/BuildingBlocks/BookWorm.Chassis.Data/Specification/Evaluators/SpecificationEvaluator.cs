namespace BookWorm.Chassis.Data.Specification.Evaluators;

public sealed class SpecificationEvaluator
{
    private SpecificationEvaluator()
    {
        CriteriaEvaluators.AddRange([
            WhereEvaluator.Instance,
            SearchEvaluator.Instance,
            IgnoreQueryFiltersEvaluator.Instance,
            AsNoTrackingEvaluator.Instance,
        ]);

        Evaluators.AddRange([
            WhereEvaluator.Instance,
            SearchEvaluator.Instance,
            IncludeStringEvaluator.Instance,
            IncludeEvaluator.Instance,
            OrderEvaluator.Instance,
            PaginationEvaluator.Instance,
            AsNoTrackingEvaluator.Instance,
            AsTrackingEvaluator.Instance,
            IgnoreQueryFiltersEvaluator.Instance,
            AsSplitQueryEvaluator.Instance,
        ]);
    }

    public static SpecificationEvaluator Instance { get; } = new();

    private List<IEvaluator> CriteriaEvaluators { get; } = [];
    private List<IEvaluator> Evaluators { get; } = [];

    /// <summary>
    ///     Applies the configured specification rules to an <see cref="IQueryable{T}" />.
    /// </summary>
    /// <typeparam name="T">The entity type being queried.</typeparam>
    /// <param name="query">The base query to transform.</param>
    /// <param name="specification">The specification containing query rules.</param>
    /// <param name="evaluateCriteriaOnly">
    ///     When <see langword="true" />, evaluates only filtering, search, query-filter, and no-tracking criteria
    ///     (suitable for count queries).
    /// </param>
    /// <returns>The transformed <see cref="IQueryable{T}" />.</returns>
    public IQueryable<T> GetQuery<T>(
        IQueryable<T> query,
        ISpecification<T> specification,
        bool evaluateCriteriaOnly = false
    )
        where T : class
    {
        ArgumentNullException.ThrowIfNull(specification);

        var evaluators = evaluateCriteriaOnly ? CriteriaEvaluators : Evaluators;

        foreach (var evaluator in evaluators)
        {
            query = evaluator.GetQuery(query, specification);
        }

        return query;
    }
}
