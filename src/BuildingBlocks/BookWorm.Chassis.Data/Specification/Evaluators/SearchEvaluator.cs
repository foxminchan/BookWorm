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
        Dictionary<int, List<SearchExpression<T>>> groups = [];

        foreach (var expression in span)
        {
            if (!groups.TryGetValue(expression.SearchGroup, out var list))
            {
                list = [];
                groups[expression.SearchGroup] = list;
            }

            list.Add(expression);
        }

        return groups.Values.Aggregate(source, (current, list) =>
            list.Count == 1
                ? current.ApplySingleLike(list[0])
                : current.ApplyLikesAsOrGroup(CollectionsMarshal.AsSpan(list))
        );
    }
}
