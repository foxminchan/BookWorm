namespace BookWorm.Chat.Orchestration.Executors.Validation;

public interface IPromptSafetyEvaluator
{
    /// <summary>
    ///     Evaluates the specified prompt content for safety violations.
    /// </summary>
    /// <param name="content">The prompt text to inspect.</param>
    /// <returns>A <see cref="PromptSafetyResult" /> describing whether the content is safe.</returns>
    PromptSafetyResult Evaluate(string content);
}
