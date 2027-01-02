using Vogen;

namespace BookWorm.Rating.Domain.AggregatesModel.FeedbackAggregate;

[ValueObject<Guid>(Conversions.SystemTextJson)]
public readonly partial struct FeedbackId;
