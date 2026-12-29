namespace BookWorm.Ordering.WebHooks.Domain.Exceptions;

internal sealed class WebHooksDomainException : Exception
{
    public WebHooksDomainException(string message)
        : base(message) { }

    public WebHooksDomainException(string message, Exception innerException)
        : base(message, innerException) { }
}
