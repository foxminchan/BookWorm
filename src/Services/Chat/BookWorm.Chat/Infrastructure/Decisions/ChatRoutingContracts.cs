using System.ComponentModel;

namespace BookWorm.Chat.Infrastructure.Decisions;

internal enum RouteTarget : byte
{
    [Description("Route to the Book specialist agent.")]
    Book = 0,

    [Description("Route to the QA customer service specialist agent.")]
    QA = 1,

    [Description("Route to the Rating and review specialist agent.")]
    Rating = 2,

    [Description("Reject non-English user input.")]
    NonEnglish = 3,

    [Description("Reject out-of-scope user input.")]
    OutOfScope = 4,

    [Description("Reject unsafe or prompt-injection user input.")]
    UnsafeInput = 5,
}

internal sealed record RoutingDecision(
    RouteTarget Target,
    ChatMessage Message,
    string? RejectionReason = null,
    double Confidence = 1.0,
    IReadOnlyList<ChatMessage>? Messages = null
)
{
    public IReadOnlyList<ChatMessage> EffectiveMessages =>
        Messages is { Count: > 0 } ? Messages : [Message];

    public bool NeedsDisambiguation =>
        RejectionReason is null
        && Confidence < ChatRoutingDecisionService.RouteConfidenceThreshold
        && Target is RouteTarget.Book or RouteTarget.QA or RouteTarget.Rating;
}
