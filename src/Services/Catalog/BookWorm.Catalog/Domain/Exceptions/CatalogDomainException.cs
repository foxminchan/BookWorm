namespace BookWorm.Catalog.Domain.Exceptions;

public sealed class CatalogDomainException(string message) : DomainException(message);
