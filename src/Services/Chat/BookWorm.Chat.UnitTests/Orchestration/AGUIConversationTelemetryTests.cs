using System.Runtime.CompilerServices;
using System.Text.Json;
using AGUI.Abstractions;
using AGUI.Server;
using BookWorm.Chat.Orchestration;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using OpenTelemetry;

namespace BookWorm.Chat.UnitTests.Orchestration;

public sealed class AGUIConversationTelemetryTests
{
    [Test]
    public void GivenAGUIThreadId_WhenPushingTelemetryScope_ThenSetsAndRestoresConversationIdBaggage()
    {
        // Arrange
        var options = CreateRunOptions("thread-123");
        var previousBaggage = Baggage.Current;

        try
        {
            Baggage.ClearBaggage();

            // Act & Assert inside scope
            using (AGUIConversationTelemetry.Push(options))
            {
                Baggage
                    .GetBaggage(AGUIConversationTelemetry.ConversationIdBaggageKey)
                    .ShouldBe("thread-123");
            }

            // Assert restored after dispose
            Baggage.GetBaggage(AGUIConversationTelemetry.ConversationIdBaggageKey).ShouldBeNull();
        }
        finally
        {
            Baggage.Current = previousBaggage;
        }
    }

    [Test]
    public void GivenNullOrNonAGUIOptions_WhenPushingTelemetryScope_ThenLeavesBaggageUnchanged()
    {
        // Arrange
        var previousBaggage = Baggage.Current;

        try
        {
            Baggage.SetBaggage(AGUIConversationTelemetry.ConversationIdBaggageKey, "existing-conv");

            // Act & Assert: null options
            using (AGUIConversationTelemetry.Push(null))
            {
                Baggage
                    .GetBaggage(AGUIConversationTelemetry.ConversationIdBaggageKey)
                    .ShouldBe("existing-conv");
            }

            // Act & Assert: options without RunAgentInput
            var plainOptions = new ChatClientAgentRunOptions(new());
            using (AGUIConversationTelemetry.Push(plainOptions))
            {
                Baggage
                    .GetBaggage(AGUIConversationTelemetry.ConversationIdBaggageKey)
                    .ShouldBe("existing-conv");
            }
        }
        finally
        {
            Baggage.Current = previousBaggage;
        }
    }

    [Test]
    [Arguments("   ")]
    [Arguments("")]
    public void GivenWhitespaceOrOverlongThreadId_WhenPushingTelemetryScope_ThenDoesNotSetConversationId(
        string threadId
    )
    {
        AssertThreadIdIgnored(threadId);
    }

    [Test]
    public void GivenOverlongThreadId_WhenPushingTelemetryScope_ThenDoesNotSetConversationId()
    {
        AssertThreadIdIgnored(new('a', 257));
    }

    [Test]
    public async Task GivenAGUIWorkflowAgent_WhenRunningAsync_ThenPropagatesConversationIdDuringInnerRun()
    {
        // Arrange
        string? observedBaggage = null;
        var innerAgent = new BaggageCapturingAgent(() =>
            observedBaggage = Baggage.GetBaggage(AGUIConversationTelemetry.ConversationIdBaggageKey)
        );
        var workflowAgent = new AGUIWorkflowAgent(innerAgent);
        var options = CreateRunOptions("thread-run-async");
        var previousBaggage = Baggage.Current;

        try
        {
            Baggage.ClearBaggage();

            // Act
            await workflowAgent.RunAsync([new(ChatRole.User, "Hello")], options: options);

            // Assert
            observedBaggage.ShouldBe("thread-run-async");
            Baggage.GetBaggage(AGUIConversationTelemetry.ConversationIdBaggageKey).ShouldBeNull();
        }
        finally
        {
            Baggage.Current = previousBaggage;
        }
    }

    [Test]
    public async Task GivenAGUIWorkflowAgent_WhenRunningStreamingAsync_ThenPropagatesConversationIdDuringInnerRun()
    {
        // Arrange
        string? observedBaggage = null;
        var innerAgent = new BaggageCapturingAgent(() =>
            observedBaggage = Baggage.GetBaggage(AGUIConversationTelemetry.ConversationIdBaggageKey)
        );
        var workflowAgent = new AGUIWorkflowAgent(innerAgent);
        var options = CreateRunOptions("thread-run-stream");
        var previousBaggage = Baggage.Current;

        try
        {
            Baggage.ClearBaggage();

            // Act
            var updates = new List<AgentResponseUpdate>();
            await foreach (
                var update in workflowAgent.RunStreamingAsync(
                    [new(ChatRole.User, "Hello")],
                    options: options
                )
            )
            {
                updates.Add(update);
            }

            // Assert
            updates.ShouldNotBeEmpty();
            observedBaggage.ShouldBe("thread-run-stream");
            Baggage.GetBaggage(AGUIConversationTelemetry.ConversationIdBaggageKey).ShouldBeNull();
        }
        finally
        {
            Baggage.Current = previousBaggage;
        }
    }

    private static void AssertThreadIdIgnored(string threadId)
    {
        var options = CreateRunOptions(threadId);
        var previousBaggage = Baggage.Current;

        try
        {
            Baggage.ClearBaggage();

            using (AGUIConversationTelemetry.Push(options))
            {
                Baggage
                    .GetBaggage(AGUIConversationTelemetry.ConversationIdBaggageKey)
                    .ShouldBeNull();
            }
        }
        finally
        {
            Baggage.Current = previousBaggage;
        }
    }

    private static ChatClientAgentRunOptions CreateRunOptions(string threadId)
    {
        var input = new RunAgentInput
        {
            ThreadId = threadId,
            RunId = "run-1",
            Messages = [],
        };

        var context = input.ToChatRequestContext(JsonSerializerOptions.Web);
        return new(context.ChatOptions);
    }

    private sealed class BaggageCapturingAgent(Action onRun) : AIAgent
    {
        protected override ValueTask<AgentSession> CreateSessionCoreAsync(
            CancellationToken cancellationToken = default
        )
        {
            return ValueTask.FromResult<AgentSession>(new DummySession());
        }

        protected override ValueTask<JsonElement> SerializeSessionCoreAsync(
            AgentSession session,
            JsonSerializerOptions? jsonSerializerOptions = null,
            CancellationToken cancellationToken = default
        )
        {
            return ValueTask.FromResult(default(JsonElement));
        }

        protected override ValueTask<AgentSession> DeserializeSessionCoreAsync(
            JsonElement serializedState,
            JsonSerializerOptions? jsonSerializerOptions = null,
            CancellationToken cancellationToken = default
        )
        {
            return ValueTask.FromResult<AgentSession>(new DummySession());
        }

        protected override Task<AgentResponse> RunCoreAsync(
            IEnumerable<ChatMessage> messages,
            AgentSession? session = null,
            AgentRunOptions? options = null,
            CancellationToken cancellationToken = default
        )
        {
            onRun();
            return Task.FromResult(new AgentResponse(new ChatMessage(ChatRole.Assistant, "ok")));
        }

        protected override async IAsyncEnumerable<AgentResponseUpdate> RunCoreStreamingAsync(
            IEnumerable<ChatMessage> messages,
            AgentSession? session = null,
            AgentRunOptions? options = null,
            [EnumeratorCancellation] CancellationToken cancellationToken = default
        )
        {
            onRun();
            await Task.CompletedTask;
            yield return new(ChatRole.Assistant, "ok");
        }

        private sealed class DummySession : AgentSession;
    }
}
