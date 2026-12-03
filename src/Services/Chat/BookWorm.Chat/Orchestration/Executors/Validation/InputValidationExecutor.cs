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

    private static bool IsPureToolResultResumeTurn(IReadOnlyList<ChatMessage> messages)
    {
        return messages.Count > 0
            && messages[^1].Role == ChatRole.Tool
            && messages[^1].Contents.OfType<FunctionResultContent>().Any();
    }

    private const int MaxHistoryMessages = 50;

    private InputValidationResult ValidateMessages(IReadOnlyList<ChatMessage> messages)
    {
        List<ChatMessage> filtered =
        [
            .. messages.Where(m => m.Role != ChatRole.System).TakeLast(MaxHistoryMessages),
        ];

        if (filtered.Count == 0)
        {
            var emptyOutcome = validationService.Validate(string.Empty);
            return new RejectedInput(new(ChatRole.Assistant, emptyOutcome.RejectionReason!));
        }

        ChatMessage? lastValidatedUserMessage = null;
        var hasUserMessages = false;

        for (var i = 0; i < filtered.Count; i++)
        {
            if (filtered[i].Role != ChatRole.User)
            {
                continue;
            }

            hasUserMessages = true;
            var outcome = validationService.Validate(filtered[i].Text);

            if (!outcome.IsAccepted)
            {
                return new RejectedInput(new(ChatRole.Assistant, outcome.RejectionReason!));
            }

            var sanitizedMessage = new ChatMessage(ChatRole.User, outcome.Prompt!.Value);
            filtered[i] = sanitizedMessage;
            lastValidatedUserMessage = sanitizedMessage;
        }

        if (hasUserMessages && lastValidatedUserMessage is not null)
        {
            return new AcceptedInput(lastValidatedUserMessage, filtered);
        }

        var lastIndex = filtered.Count - 1;
        var fallbackOutcome = validationService.Validate(filtered[lastIndex].Text);

        if (!fallbackOutcome.IsAccepted)
        {
            return new RejectedInput(new(ChatRole.Assistant, fallbackOutcome.RejectionReason!));
        }

        var sanitizedFallback = new ChatMessage(ChatRole.User, fallbackOutcome.Prompt!.Value);
        filtered[lastIndex] = sanitizedFallback;

        return new AcceptedInput(sanitizedFallback, filtered);
    }
}
