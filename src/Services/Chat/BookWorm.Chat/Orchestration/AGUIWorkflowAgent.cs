using System.Runtime.CompilerServices;
using BookWorm.Chat.Orchestration.Executors.Disambiguation;

namespace BookWorm.Chat.Orchestration;

internal sealed class AGUIWorkflowAgent(AIAgent innerAgent) : DelegatingAIAgent(innerAgent)
{
    protected override async Task<AgentResponse> RunCoreAsync(
        IEnumerable<ChatMessage> messages,
        AgentSession? session = null,
        AgentRunOptions? options = null,
        CancellationToken cancellationToken = default
    )
    {
        using var _ = AGUIRunContext.Push(options);
        var sanitizedMessages = SanitizeClientMessages(messages);
        return await base.RunCoreAsync(sanitizedMessages, session, options, cancellationToken)
            .ConfigureAwait(false);
    }

    protected override async IAsyncEnumerable<AgentResponseUpdate> RunCoreStreamingAsync(
        IEnumerable<ChatMessage> messages,
        AgentSession? session = null,
        AgentRunOptions? options = null,
        [EnumeratorCancellation] CancellationToken cancellationToken = default
    )
    {
        using var _ = AGUIRunContext.Push(options);
        var sanitizedMessages = SanitizeClientMessages(messages);

        await foreach (
            var update in base.RunCoreStreamingAsync(
                    sanitizedMessages,
                    session,
                    options,
                    cancellationToken
                )
                .ConfigureAwait(false)
        )
        {
            yield return update;
        }
    }

    /// <summary>
    ///     Strips untrusted client-supplied conversation history (<see cref="ChatRole.Assistant" />
    ///     and prior <see cref="ChatRole.Tool" /> turns) so only the new <see cref="ChatRole.User" />
    ///     message or a pure <see cref="FunctionResultContent" /> resume turn is forwarded to the
    ///     workflow. Prior turns are reconstructed server-side from <c>AzureBlobSessionStore</c>, and
    ///     <see cref="ChatRole.System" /> messages are preserved so <c>InputValidationExecutor</c>
    ///     explicitly rejects them.
    /// </summary>
    internal static IReadOnlyList<ChatMessage> SanitizeClientMessages(
        IEnumerable<ChatMessage> messages
    )
    {
        List<ChatMessage> list = [.. messages];
        if (list.Count == 0 || list.Any(static m => m.Role == ChatRole.System))
        {
            return list;
        }

        if (TryNormalizeDisambiguationResume(list, out var disambiguationResume))
        {
            return [disambiguationResume];
        }

        var lastMessage = list[^1];

        if (lastMessage.Role != ChatRole.Tool)
        {
            return [lastMessage];
        }

        List<AIContent> functionResults = [.. lastMessage.Contents.OfType<FunctionResultContent>()];
        return functionResults.Count > 0 ? [new(ChatRole.Tool, functionResults)] : [lastMessage];
    }

    /// <summary>
    ///     Converts a plain-text user reply into a <see cref="FunctionResultContent" /> when the
    ///     conversation has an unanswered <c>disambiguateRoute</c> interrupt, allowing
    ///     <see cref="WorkflowSession" /> to resume the paused <see cref="RequestPort" /> even for
    ///     clients that reply with text instead of a tool result.
    /// </summary>
    internal static IReadOnlyList<ChatMessage> NormalizeDisambiguationResume(
        IEnumerable<ChatMessage> messages
    )
    {
        List<ChatMessage> list = [.. messages];
        return TryNormalizeDisambiguationResume(list, out var resumeMessage)
            ? [resumeMessage]
            : list;
    }

    private static bool TryNormalizeDisambiguationResume(
        List<ChatMessage> list,
        out ChatMessage resumeMessage
    )
    {
        resumeMessage = null!;

        if (list.Count < 2)
        {
            return false;
        }

        var lastMessage = list[^1];
        if (lastMessage.Role != ChatRole.User || string.IsNullOrWhiteSpace(lastMessage.Text))
        {
            return false;
        }

        var pendingCall = FindUnansweredDisambiguationCall(list);
        if (
            pendingCall is null
            || !RouteDisambiguationConstants.TryParseTarget(
                lastMessage.Text,
                out var selectedTarget
            )
        )
        {
            return false;
        }

        var toolResult = new FunctionResultContent(
            pendingCall.CallId,
            RouteDisambiguationConstants.ToAgentId(selectedTarget)
        );
        resumeMessage = new(ChatRole.Tool, [toolResult]);
        return true;
    }

    private static FunctionCallContent? FindUnansweredDisambiguationCall(List<ChatMessage> messages)
    {
        HashSet<string> answeredCallIds = [with(StringComparer.Ordinal)];
        FunctionCallContent? latestPendingCall = null;

        // Walk backward before the trailing user message to find the most recent unanswered call
        messageLoop:
        for (var i = messages.Count - 2; i >= 0; i--)
        {
            foreach (var content in messages[i].Contents)
            {
                switch (content)
                {
                    case FunctionResultContent result:
                        answeredCallIds.Add(result.CallId);
                        break;
                    case FunctionCallContent call
                        when string.Equals(
                            call.Name,
                            RouteDisambiguationConstants.ToolName,
                            StringComparison.Ordinal
                        ) && !answeredCallIds.Contains(call.CallId):
                        latestPendingCall = call;
                        break messageLoop;
                }
            }
        }

        return latestPendingCall;
    }
}
