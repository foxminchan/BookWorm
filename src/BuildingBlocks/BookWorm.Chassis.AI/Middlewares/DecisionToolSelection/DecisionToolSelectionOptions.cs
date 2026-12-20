namespace BookWorm.Chassis.AI.Middlewares.DecisionToolSelection;

public sealed record DecisionToolSelectionOptions
{
    public double ProbabilityThreshold { get; init; } = 0.5;

    public int MaxContextMessages { get; init; } = 6;

    public IReadOnlySet<string> AlwaysIncludedToolNames { get; init; } =
        new HashSet<string>(StringComparer.OrdinalIgnoreCase);

    internal void Validate()
    {
        if (double.IsNaN(ProbabilityThreshold) || ProbabilityThreshold is < 0.0 or > 1.0)
        {
            throw new InvalidOperationException(
                $"{nameof(ProbabilityThreshold)} ({ProbabilityThreshold}) must be between 0.0 and 1.0."
            );
        }

        ArgumentOutOfRangeException.ThrowIfLessThan(MaxContextMessages, 1);
    }
}
