<Columns cols={2}>

<Column>

## 1. Update Event Types or Pause a Subscription

An admin updates a subscription to subscribe to all three order lifecycle events and keep it active (`PUT /api/v1/webhooks/subscriptions/{id}`).

### Payload details

- `id`: Route UUID of the existing subscription.
- `name`, `targetUrl`, `eventTypes`, `isActive`: Required replacement fields.

### Using this example

Returns `200 OK` with the updated `WebhookSubscriptionDto` (signing secret remains masked).

</Column>

<Column>

<CodeGroup dropdown>

```typescript api-client.ts
import webhooksApiClient from "@workspace/api-client/ordering/webhooks";
import useUpdateWebhookSubscription from "@workspace/api-hooks/ordering/webhooks/useUpdateWebhookSubscription";

const id = "01960a1b-3c4d-7e00-8a9b-0c1d2e3f4a01";
const body = {
	name: "Fulfillment ERP",
	targetUrl: "https://hooks.partner-erp.example/bookworm/orders",
	eventTypes: ["order.placed", "order.completed", "order.cancelled"],
	isActive: true,
};

// 1. Direct @workspace/api-client call
const updated = await webhooksApiClient.updateSubscription(id, body);

// 2. React / TanStack Query hook (@workspace/api-hooks)
const { mutate: updateSubscription } = useUpdateWebhookSubscription();
updateSubscription({ id, body });
```

```csharp RefitClient.cs
using Refit;

public interface IOrderWebHooksClient
{
    [Put("/api/v1/webhooks/subscriptions/{id}")]
    Task<WebhookSubscriptionDto> UpdateSubscriptionAsync(
        Guid id,
        [Body] UpdateSubscriptionRequest request,
        CancellationToken cancellationToken = default
    );
}

var updated = await webHooksClient.UpdateSubscriptionAsync(
    Guid.Parse("01960a1b-3c4d-7e00-8a9b-0c1d2e3f4a01"),
    new UpdateSubscriptionRequest(
        Name: "Fulfillment ERP",
        TargetUrl: "https://hooks.partner-erp.example/bookworm/orders",
        EventTypes: ["order.placed", "order.completed", "order.cancelled"],
        IsActive: true
    ),
    cancellationToken
);
```

</CodeGroup>

</Column>

</Columns>
