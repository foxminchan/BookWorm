using System.Runtime.CompilerServices;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;

namespace BookWorm.Chassis.AI.Middlewares.DecisionToolSelection;

internal static class DecisionToolSelectionMiddleware
{
    public static ChatClientBuilder UseDecisionToolSelection(
        ChatClientBuilder builder,
        IDecisionClient decisionClient,
        DecisionToolSelectionOptions? options = null,
        ILogger? logger = null
    )
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentNullException.ThrowIfNull(decisionClient);

        var resolvedOptions = options ?? new DecisionToolSelectionOptions();
        resolvedOptions.Validate();

        return builder.Use(innerClient => new DecisionToolSelectionChatClient(
            innerClient,
            decisionClient,
            resolvedOptions,
            logger
        ));
    }

    private sealed class DecisionToolSelectionChatClient(
        IChatClient innerClient,
        IDecisionClient decisionClient,
        DecisionToolSelectionOptions selectionOptions,
        ILogger? logger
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

            var state = DecisionContextFormatter.BuildConversationState(
                messages,
                selectionOptions.MaxContextMessages
            );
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

            DecisionQuestion[] questions =
            [
                .. candidates.Select(
                    static DecisionQuestion (c) =>
                        new BinaryDecisionQuestion(c.Tool.Name, c.Proposition)
                ),
            ];

            DecisionResponse response;
            try
            {
                response = await decisionClient.GetDecisionAsync(
                    state,
                    questions,
                    cancellationToken: cancellationToken
                );
            }
            catch (Exception ex)
                when (ex is not OperationCanceledException
                    || !cancellationToken.IsCancellationRequested
                )
            {
                logger?.LogWarning(
                    ex,
                    "[{Middleware}] Decision tool selection failed; failing open with all {ToolCount} tools.",
                    nameof(DecisionToolSelectionMiddleware),
                    options.Tools.Count
                );
                return options;
            }

            var selectedTools = ResolveSelectedTools(
                options.Tools,
                alwaysIncluded,
                candidates,
                response
            );

            var filteredOptions = options.Clone();
            filteredOptions.Tools = selectedTools;
            return filteredOptions;
        }

        private (HashSet<AITool> AlwaysIncluded, List<Candidate> Candidates) PartitionTools(
            IList<AITool> tools,
            string? requiredToolName
        )
        {
            HashSet<AITool> alwaysIncluded = [];
            List<Candidate> candidates = [];

            foreach (var tool in tools)
            {
                if (IsAlwaysIncludedTool(tool, requiredToolName))
                {
                    alwaysIncluded.Add(tool);
                    continue;
                }

                var proposition = string.IsNullOrWhiteSpace(tool.Description)
                    ? $"The '{tool.Name}' tool should be available to handle this request."
                    : $"""
                        The '{tool.Name}' tool should be available to handle this request.
                        Tool description: {tool.Description}
                        """;

                candidates.Add(new(tool, proposition));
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

        private List<AITool> ResolveSelectedTools(
            IList<AITool> allTools,
            HashSet<AITool> alwaysIncluded,
            List<Candidate> candidates,
            DecisionResponse response
        )
        {
            Dictionary<string, double> probabilities = [with(StringComparer.Ordinal)];
            foreach (var answer in response.Answers)
            {
                if (answer is BinaryDecisionAnswer binary)
                {
                    probabilities[binary.QuestionId] = binary.TrueProbability;
                }
            }

            HashSet<AITool> selectedByDecision =
            [
                .. candidates
                    .Where(c =>
                        !probabilities.TryGetValue(c.Tool.Name, out var probability)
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

        private readonly record struct Candidate(AITool Tool, string Proposition);
    }
}
