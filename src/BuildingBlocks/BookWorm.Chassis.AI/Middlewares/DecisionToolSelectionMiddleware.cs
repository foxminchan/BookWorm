using System.Runtime.CompilerServices;
using System.Text;
using ElBruno.AI.Decisions;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;

namespace BookWorm.Chassis.AI.Middlewares;

public sealed record DecisionToolSelectionOptions
{
    public double ProbabilityThreshold { get; init; } = 0.5;

    public int MaxContextMessages { get; init; } = 6;

    public int MaxConcurrency { get; init; } = 4;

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
        ArgumentOutOfRangeException.ThrowIfLessThan(MaxConcurrency, 1);
    }
}

internal static class DecisionToolSelectionMiddleware
{
    public static ChatClientBuilder UseDecisionToolSelection(
        ChatClientBuilder builder,
        IDecisionClient decisionClient,
        DecisionToolSelectionOptions? options = null
    )
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentNullException.ThrowIfNull(decisionClient);

        var resolvedOptions = options ?? new DecisionToolSelectionOptions();
        resolvedOptions.Validate();

        return builder.Use(innerClient => new DecisionToolSelectionChatClient(
            innerClient,
            decisionClient,
            resolvedOptions
        ));
    }

    private sealed class DecisionToolSelectionChatClient(
        IChatClient innerClient,
        IDecisionClient decisionClient,
        DecisionToolSelectionOptions selectionOptions
    ) : DelegatingChatClient(innerClient)
    {
        public override async Task<ChatResponse> GetResponseAsync(
            IEnumerable<ChatMessage> messages,
            ChatOptions? options = null,
            CancellationToken cancellationToken = default
        )
        {
            var messageList = messages as IReadOnlyList<ChatMessage> ?? [.. messages];
            var filteredOptions = await SelectToolsAsync(messageList, options, cancellationToken);

            return await base.GetResponseAsync(messageList, filteredOptions, cancellationToken);
        }

        public override async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
            IEnumerable<ChatMessage> messages,
            ChatOptions? options = null,
            [EnumeratorCancellation] CancellationToken cancellationToken = default
        )
        {
            var messageList = messages as IReadOnlyList<ChatMessage> ?? [.. messages];
            var filteredOptions = await SelectToolsAsync(messageList, options, cancellationToken);

            await foreach (
                var update in base.GetStreamingResponseAsync(
                    messageList,
                    filteredOptions,
                    cancellationToken
                )
            )
            {
                yield return update;
            }
        }

        private async ValueTask<ChatOptions?> SelectToolsAsync(
            IReadOnlyList<ChatMessage> messages,
            ChatOptions? options,
            CancellationToken cancellationToken
        )
        {
            if (options?.Tools is not { Count: > 0 } || options.ToolMode is NoneChatToolMode)
            {
                return options;
            }

            var state = BuildDecisionState(messages, selectionOptions.MaxContextMessages);
            if (string.IsNullOrWhiteSpace(state))
            {
                return options;
            }

            var (alwaysIncluded, candidates) = PartitionTools(
                options.Tools,
                (options.ToolMode as RequiredChatToolMode)?.RequiredFunctionName
            );

            if (candidates.Count == 0)
            {
                return options;
            }

            var assessments = await AssessCandidatesAsync(state, candidates, cancellationToken);

            var selectedTools = ResolveSelectedTools(
                options.Tools,
                alwaysIncluded,
                candidates,
                assessments
            );

            var filteredOptions = options.Clone();
            filteredOptions.Tools = selectedTools;
            return filteredOptions;
        }

        private (
            HashSet<AITool> AlwaysIncluded,
            List<(AITool Tool, string Proposition)> Candidates
        ) PartitionTools(IList<AITool> tools, string? requiredToolName)
        {
            HashSet<AITool> alwaysIncluded = [];
            List<(AITool Tool, string Proposition)> candidates = [];

            foreach (var tool in tools)
            {
                if (IsAlwaysIncludedTool(tool, requiredToolName))
                {
                    alwaysIncluded.Add(tool);
                    continue;
                }

                var proposition = string.IsNullOrWhiteSpace(tool.Description)
                    ? $"The '{tool.Name}' tool should be available to handle this request."
                    : $"The '{tool.Name}' tool should be available to handle this request. Tool description: {tool.Description}";

                candidates.Add((tool, proposition));
            }

            return (alwaysIncluded, candidates);
        }

        private bool IsAlwaysIncludedTool(AITool tool, string? requiredToolName)
        {
            return selectionOptions.AlwaysIncludedToolNames.Contains(tool.Name)
                || (
                    requiredToolName is not null
                    && string.Equals(
                        tool.Name,
                        requiredToolName,
                        StringComparison.OrdinalIgnoreCase
                    )
                );
        }

        private async Task<double?[]> AssessCandidatesAsync(
            string state,
            List<(AITool Tool, string Proposition)> candidates,
            CancellationToken cancellationToken
        )
        {
            if (candidates.Count == 1)
            {
                return
                [
                    await AssessCandidateAsync(state, candidates[0].Proposition, cancellationToken),
                ];
            }

            var probabilities = new double?[candidates.Count];

            await Parallel.ForEachAsync(
                Enumerable.Range(0, candidates.Count),
                new ParallelOptions
                {
                    MaxDegreeOfParallelism = selectionOptions.MaxConcurrency,
                    CancellationToken = cancellationToken,
                },
                async (index, ct) =>
                {
                    probabilities[index] = await AssessCandidateAsync(
                        state,
                        candidates[index].Proposition,
                        ct
                    );
                }
            );

            return probabilities;
        }

        private async Task<double?> AssessCandidateAsync(
            string state,
            string proposition,
            CancellationToken cancellationToken
        )
        {
            try
            {
                var decision = await decisionClient.AssessAsync(
                    state,
                    proposition,
                    cancellationToken
                );
                return decision.Probability;
            }
            catch (Exception ex)
                when (ex is not OperationCanceledException
                    || !cancellationToken.IsCancellationRequested
                )
            {
                return null;
            }
        }

        private List<AITool> ResolveSelectedTools(
            IList<AITool> allTools,
            HashSet<AITool> alwaysIncluded,
            List<(AITool Tool, string Proposition)> candidates,
            double?[] probabilities
        )
        {
            HashSet<AITool> selectedByDecision =
            [
                .. candidates
                    .Where(
                        (_, index) =>
                            probabilities[index] is not { } probability
                            || probability >= selectionOptions.ProbabilityThreshold
                    )
                    .Select(static c => c.Tool),
            ];

            return
            [
                .. allTools.Where(t =>
                    alwaysIncluded.Contains(t) || selectedByDecision.Contains(t)
                ),
            ];
        }

        private static string BuildDecisionState(
            IReadOnlyList<ChatMessage> messages,
            int maxContextMessages
        )
        {
            List<ChatMessage> relevant = [with(Math.Min(messages.Count, maxContextMessages))];
            for (var i = messages.Count - 1; i >= 0 && relevant.Count < maxContextMessages; i--)
            {
                var message = messages[i];
                if (message.Role == ChatRole.System || string.IsNullOrWhiteSpace(message.Text))
                {
                    continue;
                }

                relevant.Add(message);
            }

            if (relevant.Count == 0)
            {
                return string.Empty;
            }

            relevant.Reverse();

            var sb = new StringBuilder();
            foreach (var message in relevant)
            {
                if (sb.Length > 0)
                {
                    sb.AppendLine();
                }

                sb.Append(message.Role.Value).Append(": ").Append(message.Text);
            }

            return sb.ToString();
        }
    }
}

public static class DecisionToolSelectionMiddlewareExtensions
{
    extension(ChatClientBuilder builder)
    {
        /// <summary>
        ///     Adds decision-based tool selection middleware to the chat client pipeline,
        ///     using <see cref="IDecisionClient" /> to filter <see cref="ChatOptions.Tools" /> per request.
        /// </summary>
        /// <param name="sp">The DI service provider used to resolve <see cref="IDecisionClient" />.</param>
        /// <param name="options">Optional configuration for tool selection thresholds and context.</param>
        /// <returns>The <see cref="ChatClientBuilder" /> so that additional calls can be chained.</returns>
        public ChatClientBuilder UseDecisionToolSelection(
            IServiceProvider sp,
            DecisionToolSelectionOptions? options = null
        )
        {
            ArgumentNullException.ThrowIfNull(sp);

            var decisionClient = sp.GetRequiredService<IDecisionClient>();

            return DecisionToolSelectionMiddleware.UseDecisionToolSelection(
                builder,
                decisionClient,
                options
            );
        }
    }
}
