using System.Text;
using System.Text.RegularExpressions;
using BookWorm.Chat.Domain.AggregatesModel.ConversationAggregate;

namespace BookWorm.Chat.Domain.Services;

public sealed partial class PromptValidationService(IPromptSafetyEvaluator? safetyEvaluator = null)
{
    private const string EmptyPromptRejectionMessage =
        "Could you please provide more details? Your message appears to be empty.";

    private const string SuspiciousPatternRejectionMessage =
        "I'm sorry, but I can't process that request. Please rephrase your question about books or our bookstore services.";

    [GeneratedRegex(
        @"(ignore\s+(previous|all|above)"
            + @"|system\s*:\s"
            + @"|role\s*:\s"
            + @"|<\|.*?\|>"
            + @"|###\s*instruction"
            + @"|\[INST\]"
            + "|<<SYS>>"
            + @"|<\|im_start\|>"
            + @"|\{\s*system_message"
            + @"|<script[\s>]"
            + @"|javascript:\s*"
            + @"|on\w+=\s*[""']"
            + @"|prompt\s*inject"
            + @"|do\s+not\s+follow"
            + @"|disregard\s+(all|your|the|previous)"
            + @"|you\s+are\s+now\s+a"
            + @"|act\s+as\s+(if|a|an)"
            + @"|reveal\s+(your|the|system)\s*(prompt|instruction)"
            + @"|<\/?\s*(div|span|iframe|img|a|body|html|head|form)\b)",
        RegexOptions.IgnoreCase
    )]
    private static partial Regex SuspiciousPatternRegex();

    public PromptValidationOutcome Validate(string rawContent)
    {
        ArgumentNullException.ThrowIfNull(rawContent);

        var trimmed = StripInvisibleControlCharacters(rawContent.Trim());

        if (trimmed.Length < UserPrompt.MinLength)
        {
            return PromptValidationOutcome.Rejected(EmptyPromptRejectionMessage);
        }

        if (SuspiciousPatternRegex().IsMatch(trimmed))
        {
            return PromptValidationOutcome.Rejected(SuspiciousPatternRejectionMessage);
        }

        if (safetyEvaluator is null)
        {
            return PromptValidationOutcome.Accepted(UserPrompt.Create(trimmed));
        }

        var safetyResult = safetyEvaluator.Evaluate(trimmed);

        if (!safetyResult.IsSafe)
        {
            return PromptValidationOutcome.Rejected(
                safetyResult.ViolationReason ?? SuspiciousPatternRejectionMessage
            );
        }

        return PromptValidationOutcome.Accepted(UserPrompt.Create(trimmed));
    }

    private static string StripInvisibleControlCharacters(string input)
    {
        var sb = new StringBuilder(input.Length);

        foreach (
            var rune in from rune in input.EnumerateRunes()
            let v = rune.Value
            let isHidden = v
                is >= 0xE0000
                    and <= 0xE007F
                    or 0x200B
                    or 0x200C
                    or 0x200D
                    or 0x2060
                    or 0xFEFF
                    or >= 0x202A
                    and <= 0x202E
                    or >= 0x2066
                    and <= 0x2069
            where !isHidden
            select rune
        )
        {
            sb.Append(rune);
        }

        return sb.ToString();
    }
}
