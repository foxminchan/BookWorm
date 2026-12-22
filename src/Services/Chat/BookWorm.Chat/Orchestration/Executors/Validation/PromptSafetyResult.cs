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

    /// <summary>
    ///     Creates a result indicating that the prompt content passed safety evaluation.
    /// </summary>
    /// <returns>A safe <see cref="PromptSafetyResult" />.</returns>
    public static PromptSafetyResult Safe()
    {
        return new(true, null, null);
    }

    /// <summary>
    ///     Creates a result indicating that the prompt content failed safety evaluation.
    /// </summary>
    /// <param name="reason">A human-readable explanation of the safety violation.</param>
    /// <param name="category">An optional category identifying the violated policy.</param>
    /// <returns>An unsafe <see cref="PromptSafetyResult" />.</returns>
    public static PromptSafetyResult Unsafe(string reason, string? category = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(reason);
        return new(false, reason, category);
    }
}
