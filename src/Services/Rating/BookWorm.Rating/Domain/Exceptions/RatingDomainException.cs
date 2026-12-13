namespace BookWorm.Rating.Domain.Exceptions;

public sealed class RatingDomainException(string message) : DomainException(message);
