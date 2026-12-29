using Vogen;

[assembly: VogenDefaults(
    openApiSchemaCustomizations: OpenApiSchemaCustomizations.GenerateOpenApiMappingExtensionMethod
)]

namespace BookWorm.Ordering.WebHooks;

[OpenApiMarker<WebhookSubscriptionId>]
[OpenApiMarker<WebhookDeliveryId>]
[EfCoreConverter<WebhookSubscriptionId>]
[EfCoreConverter<WebhookDeliveryId>]
public sealed partial class WebHooksApiMarker;
