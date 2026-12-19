namespace BookWorm.Chat.Infrastructure;

internal readonly record struct UserScope
{
    private const string AnonymousPrefix = "anonymous-";

    private UserScope(string value, bool isAnonymous)
    {
        Value = value;
        IsAnonymous = isAnonymous;
    }

    public string Value { get; }
    public bool IsAnonymous { get; }

    public static UserScope ForAuthenticatedUser(string userId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);
        return new(userId.Trim(), false);
    }

    public static UserScope CreateAnonymous()
    {
        return new($"{AnonymousPrefix}{Guid.CreateVersion7()}", true);
    }

    public static UserScope FromUserIdOrAnonymous(string? userId)
    {
        return string.IsNullOrWhiteSpace(userId) ? CreateAnonymous() : ForAuthenticatedUser(userId);
    }
}
