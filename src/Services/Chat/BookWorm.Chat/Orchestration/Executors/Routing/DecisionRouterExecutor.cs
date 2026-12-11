using BookWorm.Chat.Infrastructure.Decisions;
using BookWorm.Chat.Orchestration.Executors.Validation;
using ElBruno.AI.Decisions;

namespace BookWorm.Chat.Orchestration.Executors.Routing;

internal sealed class DecisionRouterExecutor(ChatRoutingDecisionService routingService)
    : Executor<AcceptedInput, RoutingDecision>(
        nameof(DecisionRouterExecutor),
        declareCrossRunShareable: true
    )
{
    public DecisionRouterExecutor(
        IDecisionClient decisionClient,
        ILogger<ChatRoutingDecisionService>? logger = null
    )
        : this(new(decisionClient, logger)) { }

    public override ValueTask<RoutingDecision> HandleAsync(
        AcceptedInput message,
        IWorkflowContext context,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentNullException.ThrowIfNull(message);

        return new(routingService.EvaluateAsync(message.EffectiveMessages, cancellationToken));
    }

    public ValueTask<RoutingDecision> HandleAsync(
        ChatMessage message,
        CancellationToken cancellationToken = default
    )
    {
        return new(routingService.EvaluateAsync(message, cancellationToken));
    }
}
