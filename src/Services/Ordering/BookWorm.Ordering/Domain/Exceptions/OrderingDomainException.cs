namespace BookWorm.Ordering.Domain.Exceptions;

public sealed class OrderingDomainException(string message) : DomainException(message);
