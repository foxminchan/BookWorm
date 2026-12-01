using Microsoft.Agents.AI.Compaction;
using Microsoft.Extensions.AI;

namespace BookWorm.Chassis.AI.Compaction;

public static class CompactionPipelineFactory
{
    /// <summary>
    ///     Creates a <see cref="CompactionProvider" /> using the configured <paramref name="options" />.
    /// </summary>
    /// <param name="options">Threshold configuration for the compaction stages.</param>
    /// <param name="summarizerClient">
    ///     Chat client used by the summarization stage. Required when
    ///     <see cref="CompactionPipelineOptions.SummarizationTokenThreshold" /> is specified.
    /// </param>
    /// <returns>A configured <see cref="CompactionProvider" />.</returns>
    public static CompactionProvider Create(
        CompactionPipelineOptions options,
        IChatClient? summarizerClient = null
    )
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(options.SlidingWindowTurnThreshold);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(options.TruncationTokenBudget);

        List<CompactionStrategy> strategies = [];

        if (options.ToolResultMessageThreshold is { } toolResultThreshold)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(toolResultThreshold);
            strategies.Add(
                new ToolResultCompactionStrategy(
                    CompactionTriggers.MessagesExceed(toolResultThreshold)
                )
            );
        }

        if (options.SummarizationTokenThreshold is { } summarizationThreshold)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(summarizationThreshold);
            ArgumentNullException.ThrowIfNull(summarizerClient);
            strategies.Add(
                new SummarizationCompactionStrategy(
                    summarizerClient,
                    CompactionTriggers.TokensExceed(summarizationThreshold)
                )
            );
        }

        strategies.Add(
            new SlidingWindowCompactionStrategy(
                CompactionTriggers.TurnsExceed(options.SlidingWindowTurnThreshold)
            )
        );

        strategies.Add(
            new TruncationCompactionStrategy(
                CompactionTriggers.TokensExceed(options.TruncationTokenBudget)
            )
        );

        return new(new PipelineCompactionStrategy([.. strategies]));
    }

    /// <summary>
    ///     Creates a 4-stage compaction pipeline using <see cref="CompactionPipelineOptions.Full" />
    ///     (or a customized <paramref name="options" /> override).
    /// </summary>
    /// <param name="summarizerClient">
    ///     Chat client used by the summarization stage. Required when
    ///     <see cref="CompactionPipelineOptions.SummarizationTokenThreshold" /> is specified in <paramref name="options" />.
    /// </param>
    /// <param name="options">Threshold configuration for the compaction stages.</param>
    /// <returns>A configured <see cref="CompactionProvider" />.</returns>
    public static CompactionProvider CreateFull(
        IChatClient summarizerClient,
        CompactionPipelineOptions? options = null
    )
    {
        ArgumentNullException.ThrowIfNull(summarizerClient);

        if (options is not null && options.SummarizationTokenThreshold is null)
        {
            throw new ArgumentException(
                "SummarizationTokenThreshold must be specified for CreateFull. Use CreateLight or Create for pipelines without summarization.",
                nameof(options)
            );
        }

        return Create(options ?? CompactionPipelineOptions.Full, summarizerClient);
    }

    /// <summary>
    ///     Creates a 2-stage compaction pipeline using <see cref="CompactionPipelineOptions.Light" />
    ///     (or a customized <paramref name="options" /> override).
    /// </summary>
    /// <param name="options">Threshold configuration for the compaction stages.</param>
    /// <returns>A configured <see cref="CompactionProvider" />.</returns>
    public static CompactionProvider CreateLight(CompactionPipelineOptions? options = null)
    {
        return Create(options ?? CompactionPipelineOptions.Light);
    }
}
