using System.Runtime.InteropServices;
using BookWorm.Chassis.Data.Specification.Expressions;
using BookWorm.Chassis.Data.Specification.Extensions;

namespace BookWorm.Chassis.Data.Specification.Evaluators;

internal sealed class SearchEvaluator : IEvaluator
{
    private SearchEvaluator() { }

    public static SearchEvaluator Instance { get; } = new();

    public IQueryable<T> GetQuery<T>(IQueryable<T> query, ISpecification<T> specification)
        where T : class
    {
        if (specification.SearchExpressions is List<SearchExpression<T>> list)
        {
            return list.Count switch
            {
                0 => query,
                1 => query.ApplySingleLike(list[0]),
                _ => ApplyLike(query, CollectionsMarshal.AsSpan(list)),
            };
        }

        SearchExpression<T>[] materialized = [.. specification.SearchExpressions];
        return materialized.Length switch
        {
            0 => query,
            1 => query.ApplySingleLike(materialized[0]),
            _ => ApplyLike(query, materialized),
        };
    }

    private static IQueryable<T> ApplyLike<T>(
        IQueryable<T> source,
        ReadOnlySpan<SearchExpression<T>> span
    )
        where T : class
    {
        var groupStart = 0;
        for (var i = 1; i <= span.Length; i++)
        {
            if (i != span.Length && span[i].SearchGroup == span[groupStart].SearchGroup)
            {
                continue;
            }

            source = source.ApplyLikesAsOrGroup(span[groupStart..i]);
            groupStart = i;
        }

        return source;
    }
}
