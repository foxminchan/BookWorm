namespace BookWorm.Ordering.WebHooks.Domain.AggregatesModel.DeliveryAggregate;

[JsonConverter(typeof(JsonStringEnumConverter<WebhookDeliveryStatus>))]
public enum WebhookDeliveryStatus : byte
{
    [Description("Pending")]
    Pending = 0,

    [Description("Succeeded")]
    Succeeded = 1,

    [Description("Failed")]
    Failed = 2,

    [Description("Dead Letter")]
    DeadLettered = 3,
}
