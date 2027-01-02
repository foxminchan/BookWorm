namespace BookWorm.Basket.Domain.Exceptions;

public sealed class BasketDomainException(string message) : DomainException(message);
