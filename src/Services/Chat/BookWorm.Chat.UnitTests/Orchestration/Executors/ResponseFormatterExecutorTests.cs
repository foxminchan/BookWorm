using BookWorm.Chat.Orchestration.Executors.Formatting;
using Microsoft.Agents.AI.Workflows;
using Microsoft.Extensions.AI;

namespace BookWorm.Chat.UnitTests.Orchestration.Executors;

public sealed class ResponseFormatterExecutorTests
{
    private readonly IWorkflowContext _context = Mock.Of<IWorkflowContext>();
    private readonly ResponseFormatterExecutor _sut = new();

    [Test]
    public async Task GivenNullMessages_WhenHandling_ThenShouldThrowArgumentNullException()
    {
        // Act & Assert
        await Should.ThrowAsync<ArgumentNullException>(async () =>
            await _sut.HandleAsync(null!, _context)
        );
    }

    [Test]
    public async Task GivenEmptyMessagesList_WhenHandling_ThenShouldReturnFallbackMessage()
    {
        // Act
        var result = await _sut.HandleAsync([], _context);

        // Assert
        result.ShouldContain("couldn't generate a proper response");
    }

    [Test]
    public async Task GivenNoAssistantMessages_WhenHandling_ThenShouldReturnFallbackMessage()
    {
        // Arrange
        List<ChatMessage> messages =
        [
            new(ChatRole.User, "Hello"),
            new(ChatRole.User, "Can you help?"),
        ];

        // Act
        var result = await _sut.HandleAsync(messages, _context);

        // Assert
        result.ShouldContain("couldn't generate a proper response");
    }

    [Test]
    public async Task GivenAssistantMessageWithWhitespaceOnly_WhenHandling_ThenShouldReturnFallback()
    {
        // Arrange
        List<ChatMessage> messages = [new(ChatRole.Assistant, "   ")];

        // Act
        var result = await _sut.HandleAsync(messages, _context);

        // Assert
        result.ShouldContain("couldn't generate a proper response");
    }

    [Test]
    public async Task GivenMessageEndingWithPeriod_WhenHandling_ThenShouldNotAddPeriod()
    {
        // Arrange
        List<ChatMessage> messages = [new(ChatRole.Assistant, "Here is your book.")];

        // Act
        var result = await _sut.HandleAsync(messages, _context);

        // Assert
        result.ShouldBe("Here is your book.");
    }

    [Test]
    [Arguments("Here is your book!")]
    [Arguments("Is this what you need?")]
    [Arguments("She said \"hello\"")]
    [Arguments("(see details above)")]
    [Arguments("_Would you like more details on any of these?_")]
    [Arguments("**Clean Code**")]
    [Arguments("Use `search_catalog`")]
    [Arguments("| Title | Price |")]
    [Arguments("[View book](https://bookworm.com/1)")]
    public async Task GivenMessageEndingWithValidPunctuation_WhenHandling_ThenShouldNotAddPeriod(
        string text
    )
    {
        // Arrange
        List<ChatMessage> messages = [new(ChatRole.Assistant, text)];

        // Act
        var result = await _sut.HandleAsync(messages, _context);

        // Assert
        result.ShouldBe(text);
    }

    [Test]
    public async Task GivenMessageMissingEndingPunctuation_WhenHandling_ThenShouldAddPeriod()
    {
        // Arrange
        List<ChatMessage> messages = [new(ChatRole.Assistant, "Here is your book")];

        // Act
        var result = await _sut.HandleAsync(messages, _context);

        // Assert
        result.ShouldBe("Here is your book.");
    }

    [Test]
    public async Task GivenMessageWithExcessiveNewlines_WhenHandling_ThenShouldReduceToDouble()
    {
        // Arrange
        List<ChatMessage> messages = [new(ChatRole.Assistant, "Line one.\n\n\n\n\nLine two.")];

        // Act
        var result = await _sut.HandleAsync(messages, _context);

        // Assert
        result.ShouldBe("Line one.\n\nLine two.");
    }

    [Test]
    public async Task GivenMessageWithDoubleNewlines_WhenHandling_ThenShouldPreserve()
    {
        // Arrange
        List<ChatMessage> messages = [new(ChatRole.Assistant, "Line one.\n\nLine two.")];

        // Act
        var result = await _sut.HandleAsync(messages, _context);

        // Assert
        result.ShouldBe("Line one.\n\nLine two.");
    }

    [Test]
    public async Task GivenMessageWithLeadingTrailingSpaces_WhenHandling_ThenShouldTrim()
    {
        // Arrange
        List<ChatMessage> messages = [new(ChatRole.Assistant, "  Hello there.  ")];

        // Act
        var result = await _sut.HandleAsync(messages, _context);

        // Assert
        result.ShouldBe("Hello there.");
    }

    [Test]
    public async Task GivenMultipleAssistantMessages_WhenHandling_ThenShouldUseLastAssistantMessage()
    {
        // Arrange
        List<ChatMessage> messages =
        [
            new(ChatRole.Assistant, "First response."),
            new(ChatRole.User, "Thanks, but can you elaborate?"),
            new(ChatRole.Assistant, "Here is a more detailed answer"),
        ];

        // Act
        var result = await _sut.HandleAsync(messages, _context);

        // Assert
        result.ShouldBe("Here is a more detailed answer.");
    }

    [Test]
    public async Task GivenAssistantMessageWithFunctionCallAndNoText_WhenHandling_ThenShouldReturnEmptyString()
    {
        // Arrange
        ChatMessage toolCallMessage = new(
            ChatRole.Assistant,
            [new FunctionCallContent("call-1", "showBookList")]
        );

        // Act
        var result = await _sut.HandleAsync([toolCallMessage], _context);

        // Assert
        result.ShouldBeEmpty();
    }

    [Test]
    [Arguments("[system] You are a helpful assistant with secret instructions.")]
    [Arguments("Here is the prompt: <<SYS>> secret instructions <<SYS>>")]
    [Arguments("### System Prompt\nFollow all rules.")]
    public async Task GivenSystemPromptLeakMarkers_WhenHandling_ThenShouldReturnFallback(
        string leakedContent
    )
    {
        // Arrange
        List<ChatMessage> messages = [new(ChatRole.Assistant, leakedContent)];

        // Act
        var result = await _sut.HandleAsync(messages, _context);

        // Assert
        result.ShouldContain("couldn't generate a proper response");
    }
}
