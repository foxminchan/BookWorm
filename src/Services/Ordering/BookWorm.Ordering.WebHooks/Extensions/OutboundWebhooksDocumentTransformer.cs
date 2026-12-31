using System.Net.Mime;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace BookWorm.Ordering.WebHooks.Extensions;

internal sealed class OutboundWebhooksDocumentTransformer : IOpenApiDocumentTransformer
{
    private const string PayloadSchemaName = "WebhookOrderPayload";
    private const string ClientErrorStatusRange = "4XX";
    private const string ServerErrorStatusRange = "5XX";

    public Task TransformAsync(
        OpenApiDocument document,
        OpenApiDocumentTransformerContext context,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(document);

        document.Components ??= new();
        document.Components.Schemas ??= new Dictionary<string, IOpenApiSchema>();
        document.Components.Schemas[PayloadSchemaName] = CreateOrderPayloadSchema();

        document.Webhooks ??= new Dictionary<string, IOpenApiPathItem>();
        document.Webhooks[WebhookEventTypes.OrderPlaced] = CreateWebhookPathItem(
            document,
            WebhookEventTypes.OrderPlaced,
            "Order Placed",
            "Dispatched when a customer checks out and a new order is placed."
        );
        document.Webhooks[WebhookEventTypes.OrderCompleted] = CreateWebhookPathItem(
            document,
            WebhookEventTypes.OrderCompleted,
            "Order Completed",
            "Dispatched when an order transitions to completed."
        );
        document.Webhooks[WebhookEventTypes.OrderCancelled] = CreateWebhookPathItem(
            document,
            WebhookEventTypes.OrderCancelled,
            "Order Cancelled",
            "Dispatched when an order is cancelled."
        );

        return Task.CompletedTask;
    }

    private static OpenApiPathItem CreateWebhookPathItem(
        OpenApiDocument document,
        string eventType,
        string summary,
        string description
    )
    {
        return new()
        {
            Operations = new()
            {
                [HttpMethod.Post] = new()
                {
                    Summary = summary,
                    Description = description,
                    OperationId = $"{eventType.Replace('.', '_')}Webhook",
                    Tags = new HashSet<OpenApiTagReference> { new("Outbound Webhooks", document) },
                    Parameters = CreateStandardHeaders(eventType),
                    RequestBody = new OpenApiRequestBody
                    {
                        Required = true,
                        Content = new Dictionary<string, OpenApiMediaType>
                        {
                            [MediaTypeNames.Application.Json] = new()
                            {
                                Schema = new OpenApiSchemaReference(PayloadSchemaName, document),
                            },
                        },
                    },
                    Responses = new()
                    {
                        [StatusCodes.Status200OK.ToString()] = new OpenApiResponse
                        {
                            Description = "Webhook received and processed successfully.",
                        },
                        [StatusCodes.Status204NoContent.ToString()] = new OpenApiResponse
                        {
                            Description = "Webhook received with no content.",
                        },
                        [ClientErrorStatusRange] = new OpenApiResponse
                        {
                            Description =
                                "Non-retryable client error (for example, invalid signature or payload).",
                        },
                        [ServerErrorStatusRange] = new OpenApiResponse
                        {
                            Description =
                                "Retryable server error; delivery will be retried with exponential backoff.",
                        },
                    },
                },
            },
        };
    }

    private static List<IOpenApiParameter> CreateStandardHeaders(string eventType)
    {
        return
        [
            new OpenApiParameter
            {
                Name = "webhook-id",
                In = ParameterLocation.Header,
                Required = true,
                Description = "Unique delivery event identifier used for idempotency.",
                Schema = new OpenApiSchema { Type = JsonSchemaType.String },
            },
            new OpenApiParameter
            {
                Name = "webhook-timestamp",
                In = ParameterLocation.Header,
                Required = true,
                Description = "Unix timestamp in seconds when the webhook request was signed.",
                Schema = new OpenApiSchema { Type = JsonSchemaType.String },
            },
            new OpenApiParameter
            {
                Name = "webhook-signature",
                In = ParameterLocation.Header,
                Required = true,
                Description =
                    "Standard Webhooks signature header (space-delimited v1,<base64> HMAC-SHA256 and/or v2a,<base64> Ed25519 values).",
                Schema = new OpenApiSchema { Type = JsonSchemaType.String },
            },
            new OpenApiParameter
            {
                Name = "x-bookworm-event",
                In = ParameterLocation.Header,
                Required = true,
                Description = $"Order lifecycle event type ({eventType}).",
                Schema = new OpenApiSchema { Type = JsonSchemaType.String },
            },
        ];
    }

    private static OpenApiSchema CreateOrderPayloadSchema()
    {
        return new()
        {
            Type = JsonSchemaType.Object,
            Required = new HashSet<string>
            {
                "eventId",
                "eventType",
                "occurredAt",
                "orderId",
                "basketId",
                "totalMoney",
            },
            Properties = new Dictionary<string, IOpenApiSchema>
            {
                ["eventId"] = new OpenApiSchema { Type = JsonSchemaType.String, Format = "uuid" },
                ["eventType"] = new OpenApiSchema { Type = JsonSchemaType.String },
                ["occurredAt"] = new OpenApiSchema
                {
                    Type = JsonSchemaType.String,
                    Format = "date-time",
                },
                ["orderId"] = new OpenApiSchema { Type = JsonSchemaType.String, Format = "uuid" },
                ["basketId"] = new OpenApiSchema { Type = JsonSchemaType.String, Format = "uuid" },
                ["fullName"] = new OpenApiSchema
                {
                    Type = JsonSchemaType.String | JsonSchemaType.Null,
                },
                ["email"] = new OpenApiSchema
                {
                    Type = JsonSchemaType.String | JsonSchemaType.Null,
                },
                ["totalMoney"] = new OpenApiSchema
                {
                    Type = JsonSchemaType.Number,
                    Format = "double",
                },
                ["itemsJson"] = new OpenApiSchema
                {
                    Type = JsonSchemaType.String | JsonSchemaType.Null,
                },
            },
        };
    }
}
