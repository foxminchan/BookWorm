namespace BookWorm.Chat.Orchestration.Executors.Validation;

public readonly record struct PromptSafetyResult
{
    private PromptSafetyResult(bool isSafe, string? violationReason, string? violationCategory)
    {
        IsSafe = isSafe;
        ViolationReason = violationReason;
        ViolationCategory = violationCategory;
    }

    public bool IsSafe { get; }
    public string? ViolationReason { get; }
    public string? ViolationCategory { get; }

    public static PromptSafetyResult Safe()
    {
        return new(true, null, null);
    }

    public static PromptSafetyResult Unsafe(string reason, string? category = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(reason);
        return new(false, reason, category);
    }
}
