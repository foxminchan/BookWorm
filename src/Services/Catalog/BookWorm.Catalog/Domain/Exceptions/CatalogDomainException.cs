namespace BookWorm.Catalog.Domain.Exceptions;

internal sealed class CatalogDomainException(string message) : DomainException(message);
