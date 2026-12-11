using System.Linq.Expressions;

namespace BookWorm.Chassis.Data.Specification.Expressions;

public sealed class SearchExpression<T>
    where T : class
{
    public SearchExpression(
        Expression<Func<T, string?>> selector,
        string searchTerm,
        int searchGroup = 1
    )
    {
        ArgumentNullException.ThrowIfNull(selector);
        ArgumentException.ThrowIfNullOrEmpty(searchTerm);

        Selector = selector;
        SearchTerm = searchTerm;
        SearchGroup = searchGroup;
    }

    public Expression<Func<T, string?>> Selector { get; }

    public string SearchTerm { get; }

    public int SearchGroup { get; }
}
