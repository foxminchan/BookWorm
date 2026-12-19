namespace BookWorm.Chat.Orchestration.Executors.Formatting;

internal readonly record struct AssistantResponse
{
    public const string DefaultFallbackMessage =
        "I apologize, but I couldn't generate a proper response. Could you please try rephrasing your question?";

    private AssistantResponse(string value, bool isFallback)
    {
        Value = value;
        IsFallback = isFallback;
    }

    public string Value { get; }
    public bool IsFallback { get; }

    public static AssistantResponse Create(string formattedContent)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(formattedContent);
        return new(formattedContent.Trim(), false);
    }

    public static AssistantResponse Fallback()
    {
        return new(DefaultFallbackMessage, true);
    }
}
