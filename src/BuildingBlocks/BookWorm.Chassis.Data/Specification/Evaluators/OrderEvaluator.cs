using BookWorm.Chassis.Data.Specification.Expressions;

namespace BookWorm.Chassis.Data.Specification.Evaluators;

internal sealed class OrderEvaluator : IEvaluator
{
    private OrderEvaluator() { }

    public static OrderEvaluator Instance { get; } = new();

    public IQueryable<T> GetQuery<T>(IQueryable<T> query, ISpecification<T> specification)
        where T : class
    {
        if (specification.OrderExpressions is null)
        {
            return query;
        }

        IOrderedQueryable<T>? orderedQuery = null;
        var hasPrimaryOrder = false;

        foreach (var orderExpression in specification.OrderExpressions)
        {
            if (IsPrimaryOrder(orderExpression.OrderType))
            {
                if (hasPrimaryOrder)
                {
                    throw new InvalidOperationException(
                        "Only one OrderBy or OrderByDescending is allowed."
                    );
                }

                hasPrimaryOrder = true;
            }
            else if (orderedQuery is null)
            {
                throw new InvalidOperationException(
                    "ThenBy or ThenByDescending requires an OrderBy or OrderByDescending first."
                );
            }

            orderedQuery = ApplyOrder(query, orderedQuery, orderExpression);
        }

        return orderedQuery ?? query;
    }

    private static bool IsPrimaryOrder(OrderType orderType)
    {
        return orderType is OrderType.OrderBy or OrderType.OrderByDescending;
    }

    private static IOrderedQueryable<T> ApplyOrder<T>(
        IQueryable<T> query,
        IOrderedQueryable<T>? orderedQuery,
        OrderExpression<T> orderExpression
    )
        where T : class
    {
        return orderExpression.OrderType switch
        {
            OrderType.OrderBy => query.OrderBy(orderExpression.KeySelector),
            OrderType.OrderByDescending => query.OrderByDescending(orderExpression.KeySelector),
            OrderType.ThenBy => orderedQuery!.ThenBy(orderExpression.KeySelector),
            OrderType.ThenByDescending => orderedQuery!.ThenByDescending(
                orderExpression.KeySelector
            ),
            _ => throw new ArgumentOutOfRangeException(
                nameof(orderExpression),
                orderExpression.OrderType,
                "Invalid order type."
            ),
        };
    }
}
