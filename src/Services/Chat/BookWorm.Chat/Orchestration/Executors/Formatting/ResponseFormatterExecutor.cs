using BookWorm.Chat.Domain.Services;

namespace BookWorm.Chat.Orchestration.Executors.Formatting;

internal sealed class ResponseFormatterExecutor()
    : Executor<List<ChatMessage>, string>(
        nameof(ResponseFormatterExecutor),
        declareCrossRunShareable: true
    )
{
    public override ValueTask<string> HandleAsync(
        List<ChatMessage> messages,
        IWorkflowContext context,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentNullException.ThrowIfNull(messages);

        var lastMessage = messages.LastOrDefault(m => m.Role == ChatRole.Assistant);

        if (
            lastMessage is not null
            && string.IsNullOrWhiteSpace(lastMessage.Text)
            && lastMessage.Contents.OfType<FunctionCallContent>().Any()
        )
        {
            return ValueTask.FromResult(string.Empty);
        }

        var formatted = ResponseFormattingService.Format(lastMessage?.Text);

        return ValueTask.FromResult(formatted.Value);
    }
}
