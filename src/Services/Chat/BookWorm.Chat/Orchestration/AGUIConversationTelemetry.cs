using AGUI.Server;
using OpenTelemetry;

namespace BookWorm.Chat.Orchestration;

internal static class AGUIConversationTelemetry
{
    internal const string ConversationIdBaggageKey = "gen_ai.conversation.id";
    private const int MaxConversationIdLength = 256;

    public static IDisposable Push(AgentRunOptions? options)
    {
        var previous = Baggage.Current;

        if (
            options is ChatClientAgentRunOptions { ChatOptions: { } chatOptions }
            && chatOptions.TryGetRunAgentInput(out var input)
            && input.ThreadId is { Length: <= MaxConversationIdLength } threadId
            && !string.IsNullOrWhiteSpace(threadId)
        )
        {
            Baggage.SetBaggage(ConversationIdBaggageKey, threadId);
        }

        return new Scope(previous);
    }

    private sealed class Scope(Baggage previous) : IDisposable
    {
        public void Dispose()
        {
            Baggage.Current = previous;
        }
    }
}
