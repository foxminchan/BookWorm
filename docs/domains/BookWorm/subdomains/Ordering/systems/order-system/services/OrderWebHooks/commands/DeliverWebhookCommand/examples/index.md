<Columns cols={2}>

<Column>

## 1. Enqueue an Outbound Webhook Delivery

Inside **Order WebHooks API**, event fan-out and delivery replay both publish `DeliverWebhookCommand` through the Wolverine transactional outbox so outbound HTTP calls are isolated from Kafka consumption and API request threads.

### Payload details

- `deliveryId`: UUID of the persisted webhook delivery record in `webhooksdb`.

### Using this example

Processed asynchronously with Standard Webhooks HMAC-SHA256 signing and exponential backoff (`1s`, `5s`, `15s` + full jitter, up to 4 attempts).

</Column>

<Column>

<CodeGroup dropdown>

```csharp WolverinePublish.cs
using BookWorm.Ordering.WebHooks.IntegrationEvents;
using Wolverine;

// Published via Wolverine transactional outbox inside OrderWebHooks
await messageContext.PublishAsync(
    new DeliverWebhookCommand(Guid.Parse("01960a1b-3c4d-7e00-8a9b-0c1d2e3f4b99"))
);
```

</CodeGroup>

</Column>

</Columns>
