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
    private const string UntrustedRoleRejectionMessage =
        "I'm sorry, but I can't process that request. Please rephrase your question about books or our bookstore services.";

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

        List<ChatMessage> validatedUserMessages = [];

        foreach (var current in messages)
        {
            if (current.Role == ChatRole.System)
            {
                return new RejectedInput(new(ChatRole.Assistant, UntrustedRoleRejectionMessage));
            }

            // Never forward untrusted client-supplied Assistant or Tool messages downstream.
            if (current.Role != ChatRole.User)
            {
                continue;
            }

            var outcome = validationService.Validate(current.Text);
            if (!outcome.IsAccepted)
            {
                return new RejectedInput(new(ChatRole.Assistant, outcome.RejectionReason!));
            }

            validatedUserMessages.Add(new(ChatRole.User, outcome.Prompt!.Value));
        }

        if (validatedUserMessages.Count == 0)
        {
            return new RejectedInput(new(ChatRole.Assistant, UntrustedRoleRejectionMessage));
        }

        return new AcceptedInput(validatedUserMessages[^1], validatedUserMessages);
    }
}
