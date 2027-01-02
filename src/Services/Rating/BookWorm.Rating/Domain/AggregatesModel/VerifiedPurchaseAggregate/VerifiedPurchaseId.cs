using Vogen;

namespace BookWorm.Rating.Domain.AggregatesModel.VerifiedPurchaseAggregate;

[ValueObject<string>(Conversions.SystemTextJson)]
public readonly partial struct VerifiedPurchaseId;
