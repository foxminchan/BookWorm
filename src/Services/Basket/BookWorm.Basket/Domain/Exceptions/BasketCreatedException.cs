namespace BookWorm.Basket.Domain.Exceptions;

public sealed class BasketCreatedException(string message) : DomainException(message);
