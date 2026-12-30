using BookWorm.Chat.Infrastructure.Decisions;

namespace BookWorm.Chat.Orchestration.Executors.RouteDisambiguation;

internal static class RouteDisambiguationConstants
{
    public const string ToolName = "disambiguateRoute";
    public const string PortName = "RouteDisambiguationPort";

    private static readonly (
        RouteTarget Target,
        string[] ExactMatches,
        string[] SubstringMatches
    )[] _routeMatchers =
    [
        (
            RouteTarget.Rating,
            [Constants.Other.Agents.RatingAgent, nameof(RouteTarget.Rating), "3"],
            ["rating", "review"]
        ),
        (
            RouteTarget.QA,
            [Constants.Other.Agents.QAAgent, nameof(RouteTarget.QA), "2"],
            ["qa", "support", "policy", "policies"]
        ),
        (
            RouteTarget.Book,
            [Constants.Other.Agents.BookAgent, nameof(RouteTarget.Book), "1"],
            ["book"]
        ),
    ];

    public static IReadOnlyList<RouteDisambiguationOption> DefaultOptions { get; } =
    [
        new(
            Constants.Other.Agents.BookAgent,
            "Book Search & Recommendations",
            "Find books, get recommendations, or add books to your basket."
        ),
        new(
            Constants.Other.Agents.QAAgent,
            "Store Policies & Support",
            "Shipping, returns, orders, accounts, or general bookstore policies."
        ),
        new(
            Constants.Other.Agents.RatingAgent,
            "Reviews & Ratings",
            "Summarize customer reviews or analyze book ratings."
        ),
    ];

    public static string ToAgentId(RouteTarget target)
    {
        return target switch
        {
            RouteTarget.QA => Constants.Other.Agents.QAAgent,
            RouteTarget.Rating => Constants.Other.Agents.RatingAgent,
            _ => Constants.Other.Agents.BookAgent,
        };
    }

    public static bool TryParseTarget(string? value, out RouteTarget target)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            target = default;
            return false;
        }

        var normalized = value.Trim();

        foreach (var (candidate, exactMatches, _) in _routeMatchers)
        {
            if (
                !Array.Exists(exactMatches, match =>
                    string.Equals(normalized, match, StringComparison.OrdinalIgnoreCase)
                )
            )
            {
                continue;
            }

            target = candidate;
            return true;
        }

        foreach (var (candidate, _, substringMatches) in _routeMatchers)
        {
            if (
                !Array.Exists(substringMatches, sub =>
                    normalized.Contains(sub, StringComparison.OrdinalIgnoreCase)
                )
            )
            {
                continue;
            }

            target = candidate;
            return true;
        }

        target = default;
        return false;
    }
}
