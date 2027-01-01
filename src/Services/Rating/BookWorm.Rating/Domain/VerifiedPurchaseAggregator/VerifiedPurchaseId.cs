using Vogen;

namespace BookWorm.Rating.Domain.VerifiedPurchaseAggregator;

[ValueObject<string>(Conversions.SystemTextJson)]
public readonly partial struct VerifiedPurchaseId;
