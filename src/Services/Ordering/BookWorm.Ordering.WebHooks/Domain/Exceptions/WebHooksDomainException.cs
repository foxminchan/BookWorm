namespace BookWorm.Ordering.WebHooks.Domain.Exceptions;

public sealed class WebHooksDomainException : Exception
{
    public WebHooksDomainException(string message)
        : base(message) { }

    public WebHooksDomainException(string message, Exception innerException)
        : base(message, innerException) { }
}
