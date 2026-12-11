using System.Linq.Expressions;

namespace BookWorm.Chassis.Data.Specification.Expressions;

public sealed class IncludeExpression
{
    public IncludeExpression(LambdaExpression expression)
    {
        ArgumentNullException.ThrowIfNull(expression);

        LambdaExpression = expression;
        PreviousPropertyType = null;
        Type = IncludeType.Include;
    }

    public IncludeExpression(LambdaExpression expression, Type previousPropertyType)
    {
        ArgumentNullException.ThrowIfNull(expression);
        ArgumentNullException.ThrowIfNull(previousPropertyType);

        LambdaExpression = expression;
        PreviousPropertyType = previousPropertyType;
        Type = IncludeType.ThenInclude;
    }

    public LambdaExpression LambdaExpression { get; }

    public Type? PreviousPropertyType { get; }

    public IncludeType Type { get; }
}
