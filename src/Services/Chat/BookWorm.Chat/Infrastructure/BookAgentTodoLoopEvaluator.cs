namespace BookWorm.Chat.Infrastructure;

internal sealed class BookAgentTodoLoopEvaluator : LoopEvaluator
{
    private readonly TodoCompletionLoopEvaluator _todoEvaluator = new(
        new() { Modes = ["execute"] }
    );

    public override ValueTask<LoopEvaluation> EvaluateAsync(
        LoopContext context,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentNullException.ThrowIfNull(context);

        return HasUnansweredFunctionCall(context.LastResponse)
            ? ValueTask.FromResult(LoopEvaluation.Stop())
            : _todoEvaluator.EvaluateAsync(context, cancellationToken);
    }

    private static bool HasUnansweredFunctionCall(AgentResponse response)
    {
        var answeredCallIds = new HashSet<string>(StringComparer.Ordinal);
        List<FunctionCallContent>? functionCalls = null;

        foreach (var message in response.Messages)
        {
            foreach (var content in message.Contents)
            {
                switch (content)
                {
                    case FunctionResultContent result when !string.IsNullOrEmpty(result.CallId):
                        answeredCallIds.Add(result.CallId);
                        break;
                    case FunctionCallContent call:
                        functionCalls ??= [];
                        functionCalls.Add(call);
                        break;
                }
            }
        }

        return functionCalls is not null
            && functionCalls.Any(call =>
                string.IsNullOrEmpty(call.CallId) || !answeredCallIds.Contains(call.CallId)
            );
    }
}
