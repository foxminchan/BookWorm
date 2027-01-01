using Vogen;

namespace BookWorm.Rating.Domain.VerifiedPurchaseAggregator;

[ValueObject<Guid>(Conversions.SystemTextJson)]
public readonly partial struct OrderId;
