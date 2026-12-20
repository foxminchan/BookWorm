namespace BookWorm.Chat.Orchestration.Executors.Validation;

internal readonly record struct UserPrompt
{
    private const int MaxLength = 2000;
    public const int MinLength = 1;
    public const int TruncateLength = 1900;
    public const string TruncationSuffix = "... [Message truncated due to length]";

    private UserPrompt(string value, bool wasTruncated)
    {
        Value = value;
        WasTruncated = wasTruncated;
    }

    public string Value { get; }
    public bool WasTruncated { get; }

    public static UserPrompt Create(string rawContent)
    {
        ArgumentNullException.ThrowIfNull(rawContent);

        var trimmed = rawContent.Trim();

        return trimmed.Length switch
        {
            < MinLength => throw new ArgumentException(
                "User prompt cannot be empty or whitespace.",
                nameof(rawContent)
            ),
            > MaxLength => new($"{trimmed[..TruncateLength]}{TruncationSuffix}", true),
            _ => new(trimmed, false),
        };
    }
}
