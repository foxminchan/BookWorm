using System.Text.Json.Serialization;

namespace BookWorm.Rating.Domain.FeedbackAggregator;

[JsonConverter(typeof(JsonStringEnumConverter<ModerationStatus>))]
public enum ModerationStatus : byte
{
    [Description("Approved")]
    Approved = 0,

    [Description("Pending Moderation")]
    Pending = 1,

    [Description("Flagged for Review")]
    Flagged = 2,

    [Description("Rejected")]
    Rejected = 3,
}
