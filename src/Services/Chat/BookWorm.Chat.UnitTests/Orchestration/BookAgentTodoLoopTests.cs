using BookWorm.Chat.Infrastructure;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;

namespace BookWorm.Chat.UnitTests.Orchestration;

public sealed class BookAgentTodoLoopTests
{
    [Test]
    public async Task GivenPlanModeWithIncompleteTodos_WhenRunningWrappedAgent_ThenShouldRunOnceAndStop()
    {
        // Arrange
        var (todoProvider, modeProvider) = HarnessProviderFactory.CreatePlanningProviders();
        var callCount = 0;

        var chatClientMock = CreateChatClientMock(
            (_, _) =>
            {
                callCount++;
                return new(new ChatMessage(ChatRole.Assistant, "Here is my plan."));
            }
        );

        var innerAgent = new ChatClientAgent(
            chatClientMock.Object,
            new ChatClientAgentOptions
            {
                Name = Constants.Other.Agents.BookAgent,
                AIContextProviders = [todoProvider, modeProvider],
            }
        );

        var loopAgent = HarnessProviderFactory.WrapWithTodoLoop(innerAgent, BuildConfiguration(5));
        var session = await loopAgent.CreateSessionAsync();
        await modeProvider.SetModeAsync(session, "plan");
        await AddTodoAsync(todoProvider, innerAgent, session, "Search catalog for sci-fi books");

        // Act
        var response = await loopAgent.RunAsync("Find sci-fi books", session);

        // Assert
        callCount.ShouldBe(1);
        response.Text.ShouldBe("Here is my plan.");
    }

    [Test]
    public async Task GivenExecuteModeWithIncompleteTodos_WhenRunningWrappedAgent_ThenShouldLoopUntilCompletedWithoutSurfacingInternalPrompt()
    {
        // Arrange
        var (todoProvider, modeProvider) = HarnessProviderFactory.CreatePlanningProviders();
        var callCount = 0;
        var chatClientMock = new Mock<IChatClient>();

        var innerAgent = new ChatClientAgent(
            chatClientMock.Object,
            new ChatClientAgentOptions
            {
                Name = Constants.Other.Agents.BookAgent,
                AIContextProviders = [todoProvider, modeProvider],
            }
        );

        var loopAgent = HarnessProviderFactory.WrapWithTodoLoop(innerAgent, BuildConfiguration(5));
        var session = await loopAgent.CreateSessionAsync();

        SetupChatClientMock(chatClientMock, async (_, ct) =>
        {
            callCount++;

            if (callCount != 2)
            {
                return new(new ChatMessage(ChatRole.Assistant, $"Step {callCount} done."));
            }

            var items = await todoProvider.GetAllTodosAsync(session, ct);
            foreach (var item in items)
            {
                item.IsComplete = true;
            }

            return new(new ChatMessage(ChatRole.Assistant, $"Step {callCount} done."));
        });

        await modeProvider.SetModeAsync(session, "execute");
        await AddTodoAsync(todoProvider, innerAgent, session, "Compare top 3 sci-fi novels");

        // Act
        var response = await loopAgent.RunAsync("Proceed with the plan", session);

        // Assert
        response.Text.ShouldContain("Step 2 done.");
        callCount.ShouldBe(2);
        response.Messages.ShouldAllBe(m => m.Role == ChatRole.Assistant);
    }

    [Test]
    public async Task GivenExecuteModeWithUnansweredHandoffCall_WhenRunningWrappedAgent_ThenShouldStopImmediately()
    {
        // Arrange
        var (todoProvider, modeProvider) = HarnessProviderFactory.CreatePlanningProviders();
        var callCount = 0;

        var chatClientMock = CreateChatClientMock(
            (_, _) =>
            {
                callCount++;
                return new(
                    new ChatMessage(
                        ChatRole.Assistant,
                        [
                            new FunctionCallContent(
                                "call-handoff-1",
                                $"handoff_to_{Constants.Other.Agents.RatingAgent}"
                            ),
                        ]
                    )
                );
            }
        );

        var innerAgent = new ChatClientAgent(
            chatClientMock.Object,
            new ChatClientAgentOptions
            {
                Name = Constants.Other.Agents.BookAgent,
                AIContextProviders = [todoProvider, modeProvider],
                UseProvidedChatClientAsIs = true,
            }
        );

        var loopAgent = HarnessProviderFactory.WrapWithTodoLoop(innerAgent, BuildConfiguration(5));
        var session = await loopAgent.CreateSessionAsync();
        await modeProvider.SetModeAsync(session, "execute");
        await AddTodoAsync(todoProvider, innerAgent, session, "Check reviews for Dune");

        // Act
        var response = await loopAgent.RunAsync("Summarize reviews for Dune", session);

        // Assert
        callCount.ShouldBe(1);
        response
            .Messages.SelectMany(m => m.Contents)
            .OfType<FunctionCallContent>()
            .ShouldContain(c => c.Name == $"handoff_to_{Constants.Other.Agents.RatingAgent}");
    }

    [Test]
    public async Task GivenExecuteModeWithNeverCompletedTodos_WhenRunningWrappedAgent_ThenShouldStopAtConfiguredMaxIterations()
    {
        // Arrange
        var (todoProvider, modeProvider) = HarnessProviderFactory.CreatePlanningProviders();
        var callCount = 0;

        var chatClientMock = CreateChatClientMock(
            (_, _) =>
            {
                callCount++;
                return new(new ChatMessage(ChatRole.Assistant, $"Pass {callCount}"));
            }
        );

        var innerAgent = new ChatClientAgent(
            chatClientMock.Object,
            new ChatClientAgentOptions
            {
                Name = Constants.Other.Agents.BookAgent,
                AIContextProviders = [todoProvider, modeProvider],
            }
        );

        var loopAgent = HarnessProviderFactory.WrapWithTodoLoop(innerAgent, BuildConfiguration(2));
        var session = await loopAgent.CreateSessionAsync();
        await modeProvider.SetModeAsync(session, "execute");
        await AddTodoAsync(todoProvider, innerAgent, session, "Remaining task");

        // Act
        _ = await loopAgent.RunAsync("Execute plan", session);

        // Assert
        callCount.ShouldBe(2);
    }

    [Test]
    [Arguments(0)]
    [Arguments(-3)]
    public async Task GivenNonPositiveMaxIterations_WhenWrappingWithTodoLoop_ThenShouldFallbackToDefaultMaxIterations(
        int configuredMaxIterations
    )
    {
        // Arrange
        var (todoProvider, modeProvider) = HarnessProviderFactory.CreatePlanningProviders();
        var callCount = 0;

        var chatClientMock = CreateChatClientMock(
            (_, _) =>
            {
                callCount++;
                return new(new ChatMessage(ChatRole.Assistant, $"Pass {callCount}"));
            }
        );

        var innerAgent = new ChatClientAgent(
            chatClientMock.Object,
            new ChatClientAgentOptions
            {
                Name = Constants.Other.Agents.BookAgent,
                AIContextProviders = [todoProvider, modeProvider],
            }
        );

        var loopAgent = HarnessProviderFactory.WrapWithTodoLoop(
            innerAgent,
            BuildConfiguration(configuredMaxIterations)
        );
        var session = await loopAgent.CreateSessionAsync();
        await modeProvider.SetModeAsync(session, "execute");
        await AddTodoAsync(todoProvider, innerAgent, session, "Remaining task");

        // Act
        _ = await loopAgent.RunAsync("Execute plan", session);

        // Assert
        callCount.ShouldBe(5);
    }

    [Test]
    public async Task GivenExecuteModeWithUnansweredHandoffCall_WhenStreamingWrappedAgent_ThenShouldStopImmediately()
    {
        // Arrange
        var (todoProvider, modeProvider) = HarnessProviderFactory.CreatePlanningProviders();
        var callCount = 0;

        var chatClientMock = new Mock<IChatClient>();
        chatClientMock
            .Setup(x =>
                x.GetStreamingResponseAsync(
                    It.IsAny<IEnumerable<ChatMessage>>(),
                    It.IsAny<ChatOptions?>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .Returns(
                (IEnumerable<ChatMessage> _, ChatOptions? _, CancellationToken _) =>
                {
                    callCount++;
                    return StreamHandoffUpdateAsync();
                }
            );

        var innerAgent = new ChatClientAgent(
            chatClientMock.Object,
            new ChatClientAgentOptions
            {
                Name = Constants.Other.Agents.BookAgent,
                AIContextProviders = [todoProvider, modeProvider],
                UseProvidedChatClientAsIs = true,
            }
        );

        var loopAgent = HarnessProviderFactory.WrapWithTodoLoop(innerAgent, BuildConfiguration(5));
        var session = await loopAgent.CreateSessionAsync();
        await modeProvider.SetModeAsync(session, "execute");
        await AddTodoAsync(todoProvider, innerAgent, session, "Check reviews for Dune");

        // Act
        List<AgentResponseUpdate> updates = [];
        await foreach (
            var update in loopAgent.RunStreamingAsync("Summarize reviews for Dune", session)
        )
        {
            updates.Add(update);
        }

        // Assert
        callCount.ShouldBe(1);
        updates
            .SelectMany(u => u.Contents)
            .OfType<FunctionCallContent>()
            .ShouldContain(c => c.Name == $"handoff_to_{Constants.Other.Agents.RatingAgent}");
    }

    private static async IAsyncEnumerable<ChatResponseUpdate> StreamHandoffUpdateAsync()
    {
        await Task.CompletedTask;
        yield return new(
            ChatRole.Assistant,
            [
                new FunctionCallContent(
                    "call-handoff-stream-1",
                    $"handoff_to_{Constants.Other.Agents.RatingAgent}"
                ),
            ]
        );
    }

    private static async Task AddTodoAsync(
        TodoProvider todoProvider,
        AIAgent agent,
        AgentSession session,
        string title
    )
    {
#pragma warning disable MAAI001
        var context = await todoProvider.InvokingAsync(new(agent, session, new()));
#pragma warning restore MAAI001
        var addTool = context.Tools!.OfType<AIFunction>().Single(t => t.Name == "todos_add");
        await addTool.InvokeAsync(new() { ["todos"] = new[] { new { title } } });
    }

    private static Mock<IChatClient> CreateChatClientMock(
        Func<IEnumerable<ChatMessage>, CancellationToken, ChatResponse> handler
    )
    {
        var mock = new Mock<IChatClient>();
        SetupChatClientMock(mock, (messages, ct) => Task.FromResult(handler(messages, ct)));
        return mock;
    }

    private static void SetupChatClientMock(
        Mock<IChatClient> mock,
        Func<IEnumerable<ChatMessage>, CancellationToken, Task<ChatResponse>> handler
    )
    {
        mock.Setup(x =>
                x.GetResponseAsync(
                    It.IsAny<IEnumerable<ChatMessage>>(),
                    It.IsAny<ChatOptions?>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .Returns(
                (IEnumerable<ChatMessage> messages, ChatOptions? _, CancellationToken ct) =>
                    handler(messages, ct)
            );
    }

    private static IConfiguration BuildConfiguration(int maxIterations)
    {
        return new ConfigurationBuilder()
            .AddInMemoryCollection(
                new Dictionary<string, string?>
                {
                    ["Chat:Harness:Loop:MaxIterations"] = maxIterations.ToString(),
                }
            )
            .Build();
    }
}
