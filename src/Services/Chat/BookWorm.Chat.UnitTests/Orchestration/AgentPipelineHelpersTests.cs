using AgentGovernance;
using AgentGovernance.Policy;
using BookWorm.Chassis.AI.Compaction;
using BookWorm.Chassis.AI.Extensions;
using BookWorm.Chassis.AI.Middlewares;
using BookWorm.Chassis.AI.Presidio;
using BookWorm.Chat.Infrastructure;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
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

        var agent = chatClient.CreateGovernedAgent(
            services,
            "Agents/QA/qa-agent.yaml",
            Constants.Other.Agents.QAAgent,
            new()
            {
                AdditionalTools = [deniedTool],
                ConfigureAgent = inner => HarnessProviderFactory.WrapWithTodoLoop(inner, new()),
            }
        );

        // Act
        var response = await agent.RunAsync("Hello");

        // Assert
        toolExecuted.ShouldBeFalse();
        response.Text.ShouldContain("Blocked by governance policy");
    }

    [Test]
    public async Task GivenMultipleTools_WhenUsingDecisionToolSelection_ThenBatchesQuestionsAndPreservesOrder()
    {
        // Arrange
        var callCount = 0;

        var decisionClientMock = new Mock<IDecisionClient>();
        decisionClientMock
            .Setup(x =>
                x.GetDecisionAsync(
                    It.IsAny<DecisionRequest>(),
                    It.IsAny<DecisionOptions?>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(
                (DecisionRequest request, DecisionOptions? _, CancellationToken _) =>
                {
                    Interlocked.Increment(ref callCount);
                    List<DecisionAnswer> answers =
                    [
                        .. request.Questions.Select(q =>
                        {
                            var isEven =
                                q.Id.Equals("tool-0", StringComparison.Ordinal)
                                || q.Id.Equals("tool-2", StringComparison.Ordinal)
                                || q.Id.Equals("tool-4", StringComparison.Ordinal);
                            return (DecisionAnswer)
                                new BinaryDecisionAnswer(q.Id, isEven ? 0.9 : 0.1);
                        }),
                    ];
                    return new(answers);
                }
            );

        string[]? capturedToolNames = null;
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
                (IEnumerable<ChatMessage> _, ChatOptions? opts, CancellationToken _) =>
                {
                    capturedToolNames = [.. opts?.Tools?.Select(t => t.Name) ?? []];
                    return new(new ChatMessage(ChatRole.Assistant, "Done"));
                }
            );

        var services = new ServiceCollection()
            .AddSingleton(decisionClientMock.Object)
            .BuildServiceProvider();

        var client = innerClientMock
            .Object.AsBuilder()
            .UseDecisionToolSelection(services)
            .Build(services);

        AITool[] tools =
        [
            .. Enumerable
                .Range(0, 6)
                .Select(i => AIFunctionFactory.Create(() => "ok", $"tool-{i}", $"Tool {i}")),
        ];

        // Act
        await client.GetResponseAsync([new(ChatRole.User, "Run tools")], new() { Tools = tools });

        // Assert
        callCount.ShouldBe(1);
        capturedToolNames.ShouldBe(["tool-0", "tool-2", "tool-4"]);
    }

    [Test]
    public async Task GivenMultipleMessagesAndContents_WhenUsingPiiMiddleware_ThenPreservesOrder()
    {
        // Arrange
        var systemCalls = 0;
        var presidioMock = new Mock<IPresidioService>();
        presidioMock
            .Setup(x => x.AnonymizeAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns(
                async (string text, CancellationToken ct) =>
                {
                    if (text == "system-prompt")
                    {
                        Interlocked.Increment(ref systemCalls);
                    }

                    await Task.Delay(10, ct);
                    return $"[ANON:{text}]";
                }
            );

        List<ChatMessage>? capturedMessages = null;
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
                (IEnumerable<ChatMessage> msgs, ChatOptions? _, CancellationToken _) =>
                {
                    capturedMessages = [.. msgs];
                    return new(new ChatMessage(ChatRole.Assistant, "final-reply"));
                }
            );

        var services = new ServiceCollection()
            .AddSingleton(presidioMock.Object)
            .BuildServiceProvider();

        var client = innerClientMock.Object.AsBuilder().UsePIIMiddleware(services).Build(services);

        ChatMessage[] input =
        [
            new(ChatRole.System, "system-prompt"),
            new(
                ChatRole.User,
                [
                    new TextContent("u1-part1"),
                    new FunctionCallContent("call-1", "search"),
                    new TextContent("u1-part2"),
                ]
            ),
            new(ChatRole.Assistant, "a1"),
            new(ChatRole.User, "u2"),
        ];

        // Act
        var response = await client.GetResponseAsync(input);

        // Assert
        systemCalls.ShouldBe(0);
        capturedMessages.ShouldNotBeNull();
        capturedMessages.Count.ShouldBe(4);
        capturedMessages[0].Text.ShouldBe("system-prompt");
        capturedMessages[1].Contents.Count.ShouldBe(3);
        ((TextContent)capturedMessages[1].Contents[0]).Text.ShouldBe("[ANON:u1-part1]");
        capturedMessages[1].Contents[1].ShouldBeOfType<FunctionCallContent>();
        ((TextContent)capturedMessages[1].Contents[2]).Text.ShouldBe("[ANON:u1-part2]");
        capturedMessages[2].Text.ShouldBe("[ANON:a1]");
        capturedMessages[3].Text.ShouldBe("[ANON:u2]");
        response.Text.ShouldBe("[ANON:final-reply]");
    }

    [Test]
    public async Task GivenDistinctFastAndPrimaryClients_WhenDecisionSelectsFastAboveThreshold_ThenRoutesToFastClient()
    {
        // Arrange
        var fastClient = CreateStaticReplyClient("fast-reply");
        var primaryClient = CreateStaticReplyClient("primary-reply");
        var decisionClient = CreateModelRouteDecisionClient(ModelRoute.Fast, 0.85);

        using var router = DecisionModelRoutingMiddlewareExtensions.CreateDecisionRoutingChatClient(
            decisionClient,
            fastClient,
            primaryClient
        );

        // Act
        var response = await router.GetResponseAsync([new(ChatRole.User, "Hi there")]);

        // Assert
        response.Text.ShouldBe("fast-reply");
    }

    [Test]
    public async Task GivenDistinctFastAndPrimaryClients_WhenDecisionConfidenceBelowThreshold_ThenRoutesToPrimaryClient()
    {
        // Arrange
        var fastClient = CreateStaticReplyClient("fast-reply");
        var primaryClient = CreateStaticReplyClient("primary-reply");
        var decisionClient = CreateModelRouteDecisionClient(ModelRoute.Fast, 0.40);

        using var router = DecisionModelRoutingMiddlewareExtensions.CreateDecisionRoutingChatClient(
            decisionClient,
            fastClient,
            primaryClient,
            new() { FastProbabilityThreshold = 0.6 }
        );

        // Act
        var response = await router.GetResponseAsync([new(ChatRole.User, "Compare three books")]);

        // Assert
        response.Text.ShouldBe("primary-reply");
    }

    [Test]
    public void GivenSameFastAndPrimaryClient_WhenCreatingDecisionRouter_ThenReturnsPrimaryDirectly()
    {
        // Arrange
        var primaryClient = CreateStaticReplyClient("primary-reply");
        var decisionClientMock = new Mock<IDecisionClient>(MockBehavior.Strict);

        // Act
        var router = DecisionModelRoutingMiddlewareExtensions.CreateDecisionRoutingChatClient(
            decisionClientMock.Object,
            primaryClient,
            primaryClient
        );

        // Assert
        router.ShouldBeSameAs(primaryClient);
        decisionClientMock.VerifyNoOtherCalls();
    }

    [Test]
    public async Task GivenDecisionClientFailure_WhenRouting_ThenFallsBackToPrimaryClient()
    {
        // Arrange
        var fastClient = CreateStaticReplyClient("fast-reply");
        var primaryClient = CreateStaticReplyClient("primary-reply");
        var decisionClientMock = new Mock<IDecisionClient>();
        decisionClientMock
            .Setup(c =>
                c.GetDecisionAsync(
                    It.IsAny<DecisionRequest>(),
                    It.IsAny<DecisionOptions?>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .ThrowsAsync(new InvalidOperationException("Decision endpoint unavailable"));

        using var router = DecisionModelRoutingMiddlewareExtensions.CreateDecisionRoutingChatClient(
            decisionClientMock.Object,
            fastClient,
            primaryClient
        );

        // Act
        var response = await router.GetResponseAsync([new(ChatRole.User, "Hello")]);

        // Assert
        response.Text.ShouldBe("primary-reply");
    }

    [Test]
    public async Task GivenApprovalRequiredToolNames_WhenCreatingGovernedAgent_ThenSurfacesApprovalRequestWithoutExecutingTool()
    {
        // Arrange
        var policyPath = Path.Combine(
            Path.GetTempPath(),
            $"approval-test-{Guid.CreateVersion7():N}.yaml"
        );
        await File.WriteAllTextAsync(
            policyPath,
            """
            version: "1.0"
            name: "approval-test"
            default_action: allow
            rules: []
            """
        );

        try
        {
            using var kernel = new GovernanceKernel(new() { PolicyPaths = [policyPath] });

            var services = new ServiceCollection().AddSingleton(kernel).BuildServiceProvider();
            var toolExecuted = false;
            var sensitiveTool = AIFunctionFactory.Create(
                () =>
                {
                    toolExecuted = true;
                    return "done";
                },
                "handoff_to_book"
            );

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
                    new ChatResponse(
                        new ChatMessage(
                            ChatRole.Assistant,
                            [new FunctionCallContent("call-1", "handoff_to_book")]
                        )
                    )
                );

            var agent = innerClientMock.Object.CreateGovernedAgent(
                services,
                "Agents/QA/qa-agent.yaml",
                Constants.Other.Agents.QAAgent,
                new()
                {
                    AdditionalTools = [sensitiveTool],
                    ApprovalRequiredToolNames = new HashSet<string>(
                        ["handoff_to_book"],
                        StringComparer.OrdinalIgnoreCase
                    ),
                }
            );

            var session = await agent.CreateSessionAsync();

            // Act
            var response = await agent.RunAsync("Transfer me", session);

            // Assert
            toolExecuted.ShouldBeFalse();
            response
                .Messages.SelectMany(m => m.Contents)
                .OfType<ToolApprovalRequestContent>()
                .Any()
                .ShouldBeTrue();
        }
        finally
        {
            File.Delete(policyPath);
        }
    }

    private static IChatClient CreateStaticReplyClient(string replyText)
    {
        var mock = new Mock<IChatClient>();
        mock.Setup(c =>
                c.GetResponseAsync(
                    It.IsAny<IEnumerable<ChatMessage>>(),
                    It.IsAny<ChatOptions?>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(new ChatResponse(new ChatMessage(ChatRole.Assistant, replyText)));
        return mock.Object;
    }

    private static IDecisionClient CreateModelRouteDecisionClient(
        ModelRoute route,
        double confidence
    )
    {
        var mock = new Mock<IDecisionClient>();
        mock.Setup(c =>
                c.GetDecisionAsync(
                    It.IsAny<DecisionRequest>(),
                    It.IsAny<DecisionOptions?>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(
                (DecisionRequest request, DecisionOptions? _, CancellationToken _) =>
                {
                    var routeName = route.ToString();
                    return new([
                        new ChoiceDecisionAnswer(
                            request.Questions[0].Id,
                            routeName,
                            [new(routeName, confidence)]
                        ),
                    ]);
                }
            );
        return mock.Object;
    }
}
