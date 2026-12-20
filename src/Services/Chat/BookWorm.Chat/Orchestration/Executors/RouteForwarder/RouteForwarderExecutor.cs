using BookWorm.Chat.Infrastructure.Decisions;

namespace BookWorm.Chat.Orchestration.Executors.RouteForwarder;

[SendsMessage(typeof(List<ChatMessage>))]
[SendsMessage(typeof(TurnToken))]
internal sealed class RouteForwarderExecutor(string id)
    : Executor<RoutingDecision>(id, declareCrossRunShareable: true)
{
    public override async ValueTask HandleAsync(
        RoutingDecision message,
        IWorkflowContext context,
        CancellationToken cancellationToken = default
    )
    {
        await context.SendMessageAsync(
            (List<ChatMessage>)[.. message.EffectiveMessages],
            cancellationToken
        );

        await context.SendMessageAsync(new TurnToken(true), cancellationToken);
    }
}
