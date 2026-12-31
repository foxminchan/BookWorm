namespace BookWorm.Ordering.WebHooks.Configurations;

[JsonConverter(typeof(JsonStringEnumConverter<WebhookSigningMode>))]
public enum WebhookSigningMode : byte
{
    [Description("Symmetric (HMAC-SHA256 v1)")]
    Symmetric = 0,

    [Description("Asymmetric (Ed25519 v2a)")]
    Asymmetric = 1,

    [Description("Dual (HMAC-SHA256 v1 and Ed25519 v2a)")]
    Dual = 2,
}
