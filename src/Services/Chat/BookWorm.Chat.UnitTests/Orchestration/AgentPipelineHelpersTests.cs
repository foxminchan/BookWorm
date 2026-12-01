using AgentGovernance;
using AgentGovernance.Policy;
using BookWorm.Chassis.AI.Compaction;
using BookWorm.Chassis.AI.Extensions;
using BookWorm.Chassis.AI.Presidio;
using BookWorm.Chat.Infrastructure;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace BookWorm.Chat.UnitTests.Orchestration;

public sealed class AgentPipelineHelpersTests
{
    [Test]
    public void GivenDefaultFullOptions_WhenCreatingFullCompactionPipeline_ThenShouldReturnProvider()
    {
        // Arrange
        var chatClient = new Mock<IChatClient>();

        // Act
        var provider = CompactionPipelineFactory.CreateFull(chatClient.Object);

        // Assert
        provider.ShouldNotBeNull();
    }

    [Test]
    public void GivenDefaultLightOptions_WhenCreatingLightCompactionPipeline_ThenShouldReturnProvider()
    {
        // Act
        var provider = CompactionPipelineFactory.CreateLight();

        // Assert
        provider.ShouldNotBeNull();
    }

    [Test]
    public void GivenCreateFullWithNullSummarizationThreshold_WhenCreatingCompactionPipeline_ThenShouldThrow()
    {
        // Arrange
        var chatClient = new Mock<IChatClient>().Object;
        var options = new CompactionPipelineOptions { SummarizationTokenThreshold = null };

        // Act & Assert
        Should.Throw<ArgumentException>(() =>
            CompactionPipelineFactory.CreateFull(chatClient, options)
        );
    }

    [Test]
    public void GivenSummarizationThresholdWithoutClient_WhenCreatingCompactionPipeline_ThenShouldThrow()
    {
        // Act & Assert
        Should.Throw<ArgumentNullException>(() =>
            CompactionPipelineFactory.Create(CompactionPipelineOptions.Full)
        );
    }

    [Test]
    [Arguments(0, 16_000)]
    [Arguments(-1, 16_000)]
    [Arguments(10, 0)]
    [Arguments(10, -5)]
    public void GivenNonPositiveThresholds_WhenCreatingCompactionPipeline_ThenShouldThrow(
        int slidingWindowTurnThreshold,
        int truncationTokenBudget
    )
    {
        // Arrange
        var options = new CompactionPipelineOptions
        {
            SlidingWindowTurnThreshold = slidingWindowTurnThreshold,
            TruncationTokenBudget = truncationTokenBudget,
        };

        // Act & Assert
        Should.Throw<ArgumentOutOfRangeException>(() => CompactionPipelineFactory.Create(options));
    }

    [Test]
    public async Task GivenAgentPipeline_WhenInvoked_ThenShouldApplyPiiGuardrailAndInnerMiddlewareInOrder()
    {
        // Arrange
        List<string> events = [];

        var presidioMock = new Mock<IPresidioService>();
        presidioMock
            .Setup(x => x.AnonymizeAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                (string text, CancellationToken _) =>
                {
                    events.Add($"pii:{text}");
                    return text.Replace("secret@example.com", "[EMAIL]", StringComparison.Ordinal);
                }
            );

        var services = new ServiceCollection()
            .AddSingleton(presidioMock.Object)
            .BuildServiceProvider();

        var innerClientMock = new Mock<IChatClient>();
        innerClientMock
            .Setup(x =>
                x.GetResponseAsync(
                    It.IsAny<IEnumerable<ChatMessage>>(),
                    It.IsAny<ChatOptions?>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(
                (IEnumerable<ChatMessage> messages, ChatOptions? _, CancellationToken _) =>
                {
                    var text = messages.Last().Text;
                    events.Add($"model:{text}");
                    return new(new ChatMessage(ChatRole.Assistant, "All good."));
                }
            );

        var client = innerClientMock
            .Object.AsBuilder()
            .UseAgentPipeline(services, CompactionPipelineFactory.CreateLight(), inner =>
                inner.Use(
                    async (messages, options, next, ct) =>
                    {
                        events.Add("inner:before");
                        var response = await next.GetResponseAsync(messages, options, ct);
                        events.Add("inner:after");
                        return response;
                    },
                    null
                )
            )
            .Build(services);

        var agent = new ChatClientAgent(
            client,
            new ChatClientAgentOptions { Name = "test-agent", UseProvidedChatClientAsIs = true }
        );

        // Act
        var response = await agent.RunAsync("Contact secret@example.com");

        // Assert
        response.Text.ShouldBe("All good.");
        events.Count.ShouldBeGreaterThanOrEqualTo(5);
        events[0].ShouldBe("pii:Contact secret@example.com");
        events[1].ShouldBe("inner:before");
        events[2].ShouldContain("[EMAIL]");
        events[2].ShouldNotContain("secret@example.com");
        events[2].ShouldContain("<untrusted-content");
        events[3].ShouldBe("inner:after");
        events[4].ShouldBe("pii:All good.");
    }

    [Test]
    public void GivenYamlDefinition_WhenCreatingGovernedAgent_ThenShouldReturnNamedGovernedAgent()
    {
        // Arrange
        using var kernel = new GovernanceKernel(
            new()
            {
                PolicyPaths =
                [
                    Path.Combine(
                        AppContext.BaseDirectory,
                        "AI",
                        "Governance",
                        "Policies",
                        "default.yaml"
                    ),
                    Path.Combine(AppContext.BaseDirectory, "Policies", "chat-agents.yaml"),
                ],
                ConflictStrategy = ConflictResolutionStrategy.DenyOverrides,
            }
        );

        var services = new ServiceCollection().AddSingleton(kernel).BuildServiceProvider();
        var chatClient = new Mock<IChatClient>().Object;

        // Act
        var agent = chatClient.CreateGovernedAgent(
            services,
            "Agents/QA/qa-agent.yaml",
            Constants.Other.Agents.QAAgent
        );

        // Assert
        agent.ShouldNotBeNull();
        agent.Name.ShouldBe(Constants.Other.Agents.QAAgent);
    }

    [Test]
    public void GivenIncludeDeclaredMcpToolsWithoutClient_WhenCreatingGovernedAgent_ThenShouldThrow()
    {
        // Arrange
        var services = new ServiceCollection().BuildServiceProvider();
        var chatClient = new Mock<IChatClient>().Object;

        // Act & Assert
        Should.Throw<InvalidOperationException>(() =>
            chatClient.CreateGovernedAgent(
                services,
                "Agents/Book/book-agent.yaml",
                Constants.Other.Agents.BookAgent,
                new() { IncludeDeclaredMcpTools = true }
            )
        );
    }

    [Test]
    public void GivenSkillNamesWithoutAllowMcpSkills_WhenCreatingGovernedAgent_ThenShouldThrow()
    {
        // Arrange
        var services = new ServiceCollection().BuildServiceProvider();
        var chatClient = new Mock<IChatClient>().Object;

        // Act & Assert
        var exception = Should.Throw<InvalidOperationException>(() =>
            chatClient.CreateGovernedAgent(
                services,
                "Agents/QA/qa-agent.yaml",
                Constants.Other.Agents.QAAgent,
                new()
                {
                    SkillNames = new HashSet<string>(
                        ["store-policies"],
                        StringComparer.OrdinalIgnoreCase
                    ),
                }
            )
        );
        exception.Message.ShouldContain("AllowMcpSkills=true");
    }

    [Test]
    public void GivenSkillNamesWithoutClient_WhenCreatingGovernedAgent_ThenShouldThrow()
    {
        // Arrange
        var services = new ServiceCollection().BuildServiceProvider();
        var chatClient = new Mock<IChatClient>().Object;

        // Act & Assert
        var exception = Should.Throw<InvalidOperationException>(() =>
            chatClient.CreateGovernedAgent(
                services,
                "Agents/QA/qa-agent.yaml",
                Constants.Other.Agents.QAAgent,
                new()
                {
                    AllowMcpSkills = true,
                    SkillNames = new HashSet<string>(
                        ["store-policies"],
                        StringComparer.OrdinalIgnoreCase
                    ),
                }
            )
        );
        exception.Message.ShouldContain("McpClient is required");
    }

    [Test]
    public void GivenConfigureAgentReturningNull_WhenCreatingGovernedAgent_ThenShouldThrow()
    {
        // Arrange
        var services = new ServiceCollection().BuildServiceProvider();
        var chatClient = new Mock<IChatClient>().Object;

        // Act & Assert
        Should.Throw<InvalidOperationException>(() =>
            chatClient.CreateGovernedAgent(
                services,
                "Agents/QA/qa-agent.yaml",
                Constants.Other.Agents.QAAgent,
                new() { ConfigureAgent = _ => null! }
            )
        );
    }

    [Test]
    public async Task GivenGovernedAgentWrappedWithTodoLoop_WhenInvokingDeniedTool_ThenShouldBlockToolExecution()
    {
        // Arrange
        using var kernel = new GovernanceKernel(
            new()
            {
                PolicyPaths =
                [
                    Path.Combine(
                        AppContext.BaseDirectory,
                        "AI",
                        "Governance",
                        "Policies",
                        "default.yaml"
                    ),
                    Path.Combine(AppContext.BaseDirectory, "Policies", "chat-agents.yaml"),
                ],
                ConflictStrategy = ConflictResolutionStrategy.DenyOverrides,
            }
        );

        var services = new ServiceCollection().AddSingleton(kernel).BuildServiceProvider();
        var toolExecuted = false;
        var deniedTool = AIFunctionFactory.Create(
            () =>
            {
                toolExecuted = true;
                return "executed";
            },
            "execute_shell"
        );

        var callCount = 0;
        var innerClientMock = new Mock<IChatClient>();
        innerClientMock
            .Setup(x =>
                x.GetResponseAsync(
                    It.IsAny<IEnumerable<ChatMessage>>(),
                    It.IsAny<ChatOptions?>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(() =>
            {
                callCount++;
                return callCount == 1
                    ? new(
                        new ChatMessage(
                            ChatRole.Assistant,
                            [new FunctionCallContent("call-1", "execute_shell")]
                        )
                    )
                    : new ChatResponse(new ChatMessage(ChatRole.Assistant, "Blocked."));
            });

        var chatClient = innerClientMock.Object.AsBuilder().UseFunctionInvocation().Build(services);
        var configuration = new ConfigurationBuilder().Build();

        var agent = chatClient.CreateGovernedAgent(
            services,
            "Agents/QA/qa-agent.yaml",
            Constants.Other.Agents.QAAgent,
            new()
            {
                AdditionalTools = [deniedTool],
                ConfigureAgent = inner =>
                    HarnessProviderFactory.WrapWithTodoLoop(inner, configuration),
            }
        );

        // Act
        var response = await agent.RunAsync("Hello");

        // Assert
        toolExecuted.ShouldBeFalse();
        response.Text.ShouldContain("Blocked by governance policy");
    }
}
