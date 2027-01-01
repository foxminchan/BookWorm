using Vogen;

namespace BookWorm.Rating.Domain.ValueObjects;

[ValueObject<Guid>(Conversions.SystemTextJson)]
public readonly partial struct BookId;
