namespace BookWorm.Chat.Orchestration.Executors.Validation;

public interface IPromptSafetyEvaluator
{
    PromptSafetyResult Evaluate(string content);
}
