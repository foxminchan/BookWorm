using System.Linq.Expressions;

namespace BookWorm.Chassis.Data.Specification.Expressions;

public sealed class WhereExpression<T>
    where T : class
{
    public WhereExpression(Expression<Func<T, bool>> filter)
    {
        ArgumentNullException.ThrowIfNull(filter);

        Filter = filter;
    }

    public Expression<Func<T, bool>> Filter { get; }
}
