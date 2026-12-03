using Microsoft.EntityFrameworkCore;

namespace BookWorm.Chassis.Data.Specification.Evaluators;

internal sealed class AsTrackingEvaluator : IEvaluator
{
    private AsTrackingEvaluator() { }

    public static AsTrackingEvaluator Instance { get; } = new();

    public IQueryable<T> GetQuery<T>(IQueryable<T> query, ISpecification<T> specification)
        where T : class
    {
        if (specification.AsTracking)
        {
            query = query.AsTracking();
        }

        return query;
    }
}
