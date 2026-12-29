<Columns cols={2}>

<Column>

## 1. List Dead-Lettered Deliveries for a Subscription

An admin inspects dead-lettered webhook deliveries to diagnose partner outages before replaying (`GET /api/v1/webhooks/subscriptions/{subscriptionId}/deliveries?Status=DeadLettered`).

### Payload details

- `subscriptionId`: Required subscription UUID path parameter.
- `Status`: Optional filter (`Pending`, `Succeeded`, `Failed`, `DeadLettered`).
- `PageIndex`, `PageSize`: Optional pagination controls.

### Using this example

Returns `200 OK` with an array of `WebhookDeliveryDto` records and pagination headers.

</Column>

<Column>

<CodeGroup dropdown>

```typescript api-client.ts
import webhooksApiClient from "@workspace/api-client/ordering/webhooks";
import useWebhookDeliveries from "@workspace/api-hooks/ordering/webhooks/useWebhookDeliveries";

const subscriptionId = "01960a1b-3c4d-7e00-8a9b-0c1d2e3f4a01";

// 1. Direct @workspace/api-client call
const page = await webhooksApiClient.listDeliveries(subscriptionId, {
	status: "DeadLettered",
	pageIndex: 1,
	pageSize: 20,
});

// 2. React / TanStack Query hook (@workspace/api-hooks)
const { data: deliveries, isLoading } = useWebhookDeliveries(subscriptionId, {
	status: "DeadLettered",
	pageIndex: 1,
	pageSize: 20,
});
```

```csharp RefitClient.cs
using Refit;

public interface IOrderWebHooksClient
{
    [Get("/api/v1/webhooks/subscriptions/{subscriptionId}/deliveries")]
    Task<IReadOnlyList<WebhookDeliveryDto>> ListDeliveriesAsync(
        Guid subscriptionId,
        [Query] string? status = null,
        [Query] int pageIndex = 1,
        [Query] int pageSize = 20,
        CancellationToken cancellationToken = default
    );
}

var deliveries = await webHooksClient.ListDeliveriesAsync(
    Guid.Parse("01960a1b-3c4d-7e00-8a9b-0c1d2e3f4a01"),
    status: "DeadLettered",
    pageIndex: 1,
    pageSize: 20,
    cancellationToken
);
```

</CodeGroup>

</Column>

</Columns>
