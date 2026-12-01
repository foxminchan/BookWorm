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
                return new ChatResponse(new ChatMessage(ChatRole.Assistant, "Here is my plan."));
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
        AgentSession? activeSession = null;

        var chatClientMock = CreateChatClientMock(
            async (_, ct) =>
            {
                callCount++;

                if (callCount == 2 && activeSession is not null)
                {
                    var items = await todoProvider.GetAllTodosAsync(activeSession, ct);
                    foreach (var item in items)
                    {
                        item.IsComplete = true;
                    }
                }

                return new ChatResponse(
                    new ChatMessage(ChatRole.Assistant, $"Step {callCount} done.")
                );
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
        activeSession = await loopAgent.CreateSessionAsync();
        await modeProvider.SetModeAsync(activeSession, "execute");
        await AddTodoAsync(todoProvider, innerAgent, activeSession, "Compare top 3 sci-fi novels");

        // Act
        var response = await loopAgent.RunAsync("Proceed with the plan", activeSession);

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
                return new ChatResponse(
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
                return new ChatResponse(new ChatMessage(ChatRole.Assistant, $"Pass {callCount}"));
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
        await addTool.InvokeAsync(new AIFunctionArguments { ["todos"] = new[] { new { title } } });
    }

    private static Mock<IChatClient> CreateChatClientMock(
        Func<IEnumerable<ChatMessage>, CancellationToken, ChatResponse> handler
    )
    {
        return CreateChatClientMock((messages, ct) => Task.FromResult(handler(messages, ct)));
    }

    private static Mock<IChatClient> CreateChatClientMock(
        Func<IEnumerable<ChatMessage>, CancellationToken, Task<ChatResponse>> handler
    )
    {
        var mock = new Mock<IChatClient>();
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
        return mock;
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
