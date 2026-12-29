<Columns cols={2}>

<Column>

## 1. Replay a Dead-Lettered Delivery

An admin re-enqueues a dead-lettered webhook delivery after a partner endpoint recovers (`POST /api/v1/webhooks/deliveries/{id}/replay`).

### Payload details

- `id`: Required delivery UUID passed as the route parameter.
- Request body: None.

### Using this example

Returns `202 Accepted` and enqueues `DeliverWebhookCommand` through the Wolverine outbox.

</Column>

<Column>

<CodeGroup dropdown>

```typescript api-client.ts
import webhooksApiClient from "@workspace/api-client/ordering/webhooks";
import useReplayWebhookDelivery from "@workspace/api-hooks/ordering/webhooks/useReplayWebhookDelivery";

const deliveryId = "01960a1b-3c4d-7e00-8a9b-0c1d2e3f4b99";

// 1. Direct @workspace/api-client call
await webhooksApiClient.replayDelivery(deliveryId);

// 2. React / TanStack Query hook (@workspace/api-hooks)
const { mutate: replayDelivery } = useReplayWebhookDelivery();
replayDelivery(deliveryId);
```

```csharp RefitClient.cs
using Refit;

public interface IOrderWebHooksClient
{
    [Post("/api/v1/webhooks/deliveries/{id}/replay")]
    Task ReplayDeliveryAsync(Guid id, CancellationToken cancellationToken = default);
}

await webHooksClient.ReplayDeliveryAsync(
    Guid.Parse("01960a1b-3c4d-7e00-8a9b-0c1d2e3f4b99"),
    cancellationToken
);
```

</CodeGroup>

</Column>

</Columns>
