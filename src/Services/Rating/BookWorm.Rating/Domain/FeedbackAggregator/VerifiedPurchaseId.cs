using Vogen;

namespace BookWorm.Rating.Domain.FeedbackAggregator;

[ValueObject<string>(Conversions.SystemTextJson)]
public readonly partial record struct VerifiedPurchaseId;
