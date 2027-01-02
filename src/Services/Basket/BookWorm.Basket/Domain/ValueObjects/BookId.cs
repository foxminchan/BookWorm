using Vogen;

namespace BookWorm.Basket.Domain.ValueObjects;

[ValueObject<Guid>(Conversions.SystemTextJson)]
public readonly partial struct BookId;
