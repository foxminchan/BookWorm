using Vogen;

namespace BookWorm.Basket.Domain.ValueObjects;

[ValueObject<string>(Conversions.SystemTextJson)]
public readonly partial struct CustomerId;
