namespace BookWorm.Chassis.AI.Compaction;

public sealed record CompactionPipelineOptions
{
    public int? ToolResultMessageThreshold { get; init; }
    public int? SummarizationTokenThreshold { get; init; }
    public int SlidingWindowTurnThreshold { get; init; } = 20;
    public int TruncationTokenBudget { get; init; } = 32_000;

    public static CompactionPipelineOptions Full { get; } =
        new()
        {
            ToolResultMessageThreshold = 30,
            SummarizationTokenThreshold = 4_000,
            SlidingWindowTurnThreshold = 20,
            TruncationTokenBudget = 32_000,
        };

    public static CompactionPipelineOptions Light { get; } =
        new() { SlidingWindowTurnThreshold = 15, TruncationTokenBudget = 16_000 };
}
