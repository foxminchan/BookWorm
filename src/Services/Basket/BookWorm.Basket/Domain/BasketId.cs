using Vogen;

namespace BookWorm.Basket.Domain;

[ValueObject<Guid>(Conversions.SystemTextJson)]
internal readonly partial record struct BasketId;
