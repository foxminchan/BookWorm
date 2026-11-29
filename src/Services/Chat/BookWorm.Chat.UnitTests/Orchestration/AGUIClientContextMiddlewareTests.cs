using System.Text.Json;
using BookWorm.Chat.Orchestration;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;

namespace BookWorm.Chat.UnitTests.Orchestration;

public sealed class AGUIClientContextMiddlewareTests
{
    [Test]
    public async Task GivenNoAGUIContext_WhenInvoking_ThenShouldPassMessagesAndOptionsUnchanged()
    {
        // Arrange
        IEnumerable<ChatMessage>? capturedMessages = null;
        ChatOptions? capturedOptions = null;

        var innerClient = new Mock<IChatClient>();
        innerClient
            .Setup(c =>
                c.GetResponseAsync(
                    It.IsAny<IEnumerable<ChatMessage>>(),
                    It.IsAny<ChatOptions?>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .Callback<IEnumerable<ChatMessage>, ChatOptions?, CancellationToken>(
                (msgs, opts, _) =>
                {
                    capturedMessages = msgs;
                    capturedOptions = opts;
                }
            )
            .ReturnsAsync(new ChatResponse(new ChatMessage(ChatRole.Assistant, "ok")));

        using var client = innerClient.Object.AsBuilder().UseAGUIClientContext().Build();
        List<ChatMessage> input = [new(ChatRole.User, "Hello")];

        // Act
        await client.GetResponseAsync(input, new());

        // Assert
        if (capturedMessages is not null)
        {
            var chatMessages = capturedMessages as ChatMessage[] ?? [.. capturedMessages];
            chatMessages.ShouldNotBeNull();
            chatMessages.Length.ShouldBe(1);
        }

        capturedOptions.ShouldNotBeNull();
    }

    [Test]
    public async Task GivenAGUIStateContextAndClientTools_WhenInvoking_ThenShouldInjectContextAndMergeTools()
    {
        // Arrange
        List<ChatMessage>? capturedMessages = null;
        ChatOptions? capturedOptions = null;

        var innerClient = new Mock<IChatClient>();
        innerClient
            .Setup(c =>
                c.GetResponseAsync(
                    It.IsAny<IEnumerable<ChatMessage>>(),
                    It.IsAny<ChatOptions?>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .Callback<IEnumerable<ChatMessage>, ChatOptions?, CancellationToken>(
                (msgs, opts, _) =>
                {
                    capturedMessages = [.. msgs];
                    capturedOptions = opts;
                }
            )
            .ReturnsAsync(new ChatResponse(new ChatMessage(ChatRole.Assistant, "ok")));

        using var client = innerClient.Object.AsBuilder().UseAGUIClientContext().Build();

        var frontendTool = AIFunctionFactory.Create(() => "shown", "showBookCard");
        var serverTool = AIFunctionFactory.Create(() => "found", "search_catalog");

        var stateElement = JsonElement.Parse("""{"searchQuery":"dune"}""");
        var contextElement = JsonElement.Parse("""{"itemCount":2}""");

        var runOptions = new ChatClientAgentRunOptions(
            new()
            {
                Tools = [frontendTool],
                AdditionalProperties = new()
                {
                    ["ag_ui_state"] = stateElement,
                    ["ag_ui_context"] = contextElement,
                },
            }
        );

        // Act
        using (AGUIRunContext.Push(runOptions))
        {
            await client.GetResponseAsync(
                [new(ChatRole.User, "Find Dune")],
                new() { Tools = [serverTool] }
            );
        }

        // Assert
        AGUIRunContext.Current.ShouldBeNull();
        capturedMessages.ShouldNotBeNull();
        capturedMessages.Count.ShouldBe(2);
        capturedMessages[0].Role.ShouldBe(ChatRole.User);
        capturedMessages[0].Text.ShouldContain("<ag_ui_context encoding=\"json\">");
        capturedMessages[0].Text.ShouldContain("<ag_ui_state encoding=\"json\">");
        capturedMessages[0].Text.ShouldContain("dune");

        capturedOptions.ShouldNotBeNull();
        capturedOptions.Tools.ShouldNotBeNull();
        capturedOptions.Tools.Select(t => t.Name).ShouldContain("search_catalog");
        capturedOptions.Tools.Select(t => t.Name).ShouldContain("showBookCard");
    }

    [Test]
    public async Task GivenDisallowedClientTool_WhenInvoking_ThenShouldFilterOutUnlistedTool()
    {
        // Arrange
        ChatOptions? capturedOptions = null;

        var innerClient = new Mock<IChatClient>();
        innerClient
            .Setup(c =>
                c.GetResponseAsync(
                    It.IsAny<IEnumerable<ChatMessage>>(),
                    It.IsAny<ChatOptions?>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .Callback<IEnumerable<ChatMessage>, ChatOptions?, CancellationToken>(
                (_, opts, _) => capturedOptions = opts
            )
            .ReturnsAsync(new ChatResponse(new ChatMessage(ChatRole.Assistant, "ok")));

        using var client = innerClient.Object.AsBuilder().UseAGUIClientContext().Build();

        var disallowedTool = AIFunctionFactory.Create(() => "pwn", "execute_shell");
        var serverTool = AIFunctionFactory.Create(() => "found", "search_catalog");

        var runOptions = new ChatClientAgentRunOptions(new() { Tools = [disallowedTool] });

        // Act
        using (AGUIRunContext.Push(runOptions))
        {
            await client.GetResponseAsync(
                [new(ChatRole.User, "Find Dune")],
                new() { Tools = [serverTool] }
            );
        }

        // Assert
        capturedOptions.ShouldNotBeNull();
        capturedOptions.Tools.ShouldNotBeNull();
        capturedOptions.Tools.Select(t => t.Name).ShouldContain("search_catalog");
        capturedOptions.Tools.Select(t => t.Name).ShouldNotContain("execute_shell");
    }

    [Test]
    public async Task GivenAGUIStateWithoutStateOrContext_WhenInvoking_ThenShouldNotInjectContextPrompt()
    {
        // Arrange
        List<ChatMessage>? capturedMessages = null;

        var innerClient = new Mock<IChatClient>();
        innerClient
            .Setup(c =>
                c.GetResponseAsync(
                    It.IsAny<IEnumerable<ChatMessage>>(),
                    It.IsAny<ChatOptions?>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .Callback<IEnumerable<ChatMessage>, ChatOptions?, CancellationToken>(
                (msgs, _, _) => capturedMessages = [.. msgs]
            )
            .ReturnsAsync(new ChatResponse(new ChatMessage(ChatRole.Assistant, "ok")));

        using var client = innerClient.Object.AsBuilder().UseAGUIClientContext().Build();
        var runOptions = new ChatClientAgentRunOptions(new());

        // Act
        using (AGUIRunContext.Push(runOptions))
        {
            await client.GetResponseAsync([new(ChatRole.User, "Hello")], new());
        }

        // Assert
        capturedMessages.ShouldNotBeNull();
        capturedMessages.Count.ShouldBe(1);
        capturedMessages[0].Role.ShouldBe(ChatRole.User);
    }

    [Test]
    public async Task GivenAGUIContextWithoutState_WhenInvoking_ThenShouldInjectOnlyContextPrompt()
    {
        // Arrange
        List<ChatMessage>? capturedMessages = null;

        var innerClient = new Mock<IChatClient>();
        innerClient
            .Setup(c =>
                c.GetResponseAsync(
                    It.IsAny<IEnumerable<ChatMessage>>(),
                    It.IsAny<ChatOptions?>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .Callback<IEnumerable<ChatMessage>, ChatOptions?, CancellationToken>(
                (msgs, _, _) => capturedMessages = [.. msgs]
            )
            .ReturnsAsync(new ChatResponse(new ChatMessage(ChatRole.Assistant, "ok")));

        using var client = innerClient.Object.AsBuilder().UseAGUIClientContext().Build();

        var contextElement = JsonElement.Parse("""{"itemCount":2}""");
        var runOptions = new ChatClientAgentRunOptions(
            new() { AdditionalProperties = new() { ["ag_ui_context"] = contextElement } }
        );

        // Act
        using (AGUIRunContext.Push(runOptions))
        {
            await client.GetResponseAsync([new(ChatRole.User, "Hello")], new());
        }

        // Assert
        capturedMessages.ShouldNotBeNull();
        capturedMessages.Count.ShouldBe(2);
        capturedMessages[0].Text.ShouldContain("<ag_ui_context encoding=\"json\">");
        capturedMessages[0].Text.ShouldNotContain("<ag_ui_state");
    }

    [Test]
    public void GivenPushWithNonChatClientAgentRunOptions_WhenInvoked_ThenShouldReturnScopeWithoutModifyingState()
    {
        // Act & Assert - options is null
        using (AGUIRunContext.Push(null))
        {
            AGUIRunContext.Current.ShouldBeNull();
        }

        // Act & Assert - options is generic AgentRunOptions
        var genericOptions = new AgentRunOptions();
        using (AGUIRunContext.Push(genericOptions))
        {
            AGUIRunContext.Current.ShouldBeNull();
        }
    }
}
