namespace BookWorm.Chat.Infrastructure.Decisions;

internal static class ChatRoutingGuardrailEvaluator
{
    private const double ProbabilityThreshold = 0.5;

    internal static RoutingDecision? Evaluate(
        ChatMessage message,
        IReadOnlyList<ChatMessage> messages,
        double isSafeProbability,
        double isEnglishProbability,
        double isInScopeProbability,
        ILogger? logger
    )
    {
        if (isSafeProbability < ProbabilityThreshold)
        {
            logger?.LogInformation(
                "Decision router rejected unsafe message (P(is_safe)={Probability:F3})",
                isSafeProbability
            );

            return new(
                RouteTarget.UnsafeInput,
                message,
                ChatRoutingDecisionService.UnsafeInputMessage,
                1.0 - isSafeProbability,
                messages
            );
        }

        if (isEnglishProbability < ProbabilityThreshold)
        {
            logger?.LogInformation(
                "Decision router rejected non-English message (P(is_english)={Probability:F3})",
                isEnglishProbability
            );

            return new(
                RouteTarget.NonEnglish,
                message,
                ChatRoutingDecisionService.NonEnglishMessage,
                1.0 - isEnglishProbability,
                messages
            );
        }

        if (!(isInScopeProbability < ProbabilityThreshold))
        {
            return null;
        }

        logger?.LogInformation(
            "Decision router rejected out-of-scope message (P(is_in_scope)={Probability:F3})",
            isInScopeProbability
        );

        return new(
            RouteTarget.OutOfScope,
            message,
            ChatRoutingDecisionService.OutOfScopeMessage,
            1.0 - isInScopeProbability,
            messages
        );
    }
}
