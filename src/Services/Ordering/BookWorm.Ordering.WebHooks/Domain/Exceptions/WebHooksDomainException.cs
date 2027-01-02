namespace BookWorm.Ordering.WebHooks.Domain.Exceptions;

public sealed class WebHooksDomainException(string message) : DomainException(message);
