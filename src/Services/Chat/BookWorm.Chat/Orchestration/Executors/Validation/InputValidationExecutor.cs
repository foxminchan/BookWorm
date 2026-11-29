using AgentGovernance;
using BookWorm.Chat.Domain.Services;
using BookWorm.Chat.Infrastructure.Governance;

namespace BookWorm.Chat.Orchestration.Executors.Validation;

internal sealed record AcceptedInput(
    ChatMessage Message,
    IReadOnlyList<ChatMessage>? Messages = null
)
{
    public IReadOnlyList<ChatMessage> EffectiveMessages =>
        Messages is { Count: > 0 } ? Messages : [Message];
}

internal sealed record RejectedInput(ChatMessage Message);

internal union InputValidationResult(AcceptedInput, RejectedInput)
{
    public bool IsAccepted => Value is AcceptedInput;

    public readonly ChatMessage Message =>
        this switch
        {
            AcceptedInput accepted => accepted.Message,
            RejectedInput rejected => rejected.Message,
        };
}

internal sealed class InputValidationExecutor(
    PromptValidationService validationService,
    bool ignoreEmptyTurns = false
)
    : ChatProtocolExecutor(
        nameof(InputValidationExecutor),
        new() { StringMessageChatRole = ChatRole.User, AutoSendTurnToken = false },
        true
    )
{
    public InputValidationExecutor(GovernanceKernel? governanceKernel = null)
        : this(new PromptValidationService(new GovernancePromptSafetyEvaluator(governanceKernel)))
    { }

    protected override ProtocolBuilder ConfigureProtocol(ProtocolBuilder protocolBuilder)
    {
        return base.ConfigureProtocol(protocolBuilder).SendsMessage<InputValidationResult>();
    }

    public ValueTask<InputValidationResult> HandleAsync(ChatMessage message)
    {
        ArgumentNullException.ThrowIfNull(message);

        return ValueTask.FromResult(ValidateMessages([message]));
    }

    protected override async ValueTask TakeTurnAsync(
        List<ChatMessage> messages,
        IWorkflowContext context,
        bool? emitEvents,
        CancellationToken cancellationToken = default
    )
    {
        if (IsPureToolResultResumeTurn(messages) || (ignoreEmptyTurns && messages.Count == 0))
        {
            return;
        }

        var result = ValidateMessages(messages);
        await context.SendMessageAsync(result, cancellationToken).ConfigureAwait(false);
    }

    private static bool IsPureToolResultResumeTurn(List<ChatMessage> messages)
    {
        return messages.Count == 1
            && messages[0].Role == ChatRole.Tool
            && messages[0].Contents.OfType<FunctionResultContent>().Any();
    }

    private InputValidationResult ValidateMessages(IReadOnlyList<ChatMessage> messages)
    {
        if (messages.Count == 0)
        {
            var emptyOutcome = validationService.Validate(string.Empty);
            return new RejectedInput(new(ChatRole.Assistant, emptyOutcome.RejectionReason!));
        }

        List<ChatMessage> updatedMessages = [.. messages];
        ChatMessage? lastValidatedUserMessage = null;

        for (var i = 0; i < updatedMessages.Count; i++)
        {
            var current = updatedMessages[i];

            if (current.Role == ChatRole.System)
            {
                return new RejectedInput(
                    new(
                        ChatRole.Assistant,
                        "I'm sorry, but I can't process that request. Please rephrase your question about books or our bookstore services."
                    )
                );
            }

            if (current.Role != ChatRole.User)
            {
                continue;
            }

            var outcome = validationService.Validate(current.Text);
            if (!outcome.IsAccepted)
            {
                return new RejectedInput(new(ChatRole.Assistant, outcome.RejectionReason!));
            }

            var sanitizedMessage = new ChatMessage(ChatRole.User, outcome.Prompt!.Value);
            updatedMessages[i] = sanitizedMessage;
            lastValidatedUserMessage = sanitizedMessage;
        }

        if (lastValidatedUserMessage is not null)
        {
            return new AcceptedInput(lastValidatedUserMessage, updatedMessages);
        }

        var fallbackOutcome = validationService.Validate(messages[^1].Text);
        if (!fallbackOutcome.IsAccepted)
        {
            return new RejectedInput(new(ChatRole.Assistant, fallbackOutcome.RejectionReason!));
        }

        lastValidatedUserMessage = new(ChatRole.User, fallbackOutcome.Prompt!.Value);
        updatedMessages[^1] = lastValidatedUserMessage;

        return new AcceptedInput(lastValidatedUserMessage, updatedMessages);
    }
}
