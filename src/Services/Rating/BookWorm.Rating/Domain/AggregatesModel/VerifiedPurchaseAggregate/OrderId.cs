using Vogen;

namespace BookWorm.Rating.Domain.AggregatesModel.VerifiedPurchaseAggregate;

[ValueObject<Guid>(Conversions.SystemTextJson)]
public readonly partial struct OrderId;
