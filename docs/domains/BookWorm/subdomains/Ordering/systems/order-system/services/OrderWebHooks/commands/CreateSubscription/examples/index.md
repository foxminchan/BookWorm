<Columns cols={2}>

<Column>

## 1. Register a Partner Webhook Subscription

An admin registers a partner HTTPS endpoint to receive `order.placed` and `order.completed` events via **Order WebHooks API**.

### Payload details

- `name`: Partner integration display name (max `100` chars).
- `targetUrl`: HTTPS destination URL (max `500` chars, SSRF-validated).
- `eventTypes`: Subset of `order.placed`, `order.completed`, `order.cancelled`.
- `isActive`: Optional boolean (defaults to `true`).

### Using this example

Returns `201 Created` with the `CreateWebhookSubscriptionResponse` JSON payload containing the one-time `signingSecret` (`whsec_...`).

</Column>

<Column>

<CodeGroup dropdown>

```typescript api-client.ts
import webhooksApiClient from "@workspace/api-client/ordering/webhooks";
import useCreateWebhookSubscription from "@workspace/api-hooks/ordering/webhooks/useCreateWebhookSubscription";

const payload = {
	name: "Fulfillment ERP",
	targetUrl: "https://hooks.partner-erp.example/bookworm/orders",
	eventTypes: ["order.placed", "order.completed"],
	isActive: true,
};

// 1. Direct @workspace/api-client call
const created = await webhooksApiClient.createSubscription(payload);

// 2. React / TanStack Query hook (@workspace/api-hooks)
const { mutate: createSubscription, isPending } = useCreateWebhookSubscription({
	onSuccess: (subscription) => {
		console.log(`Save secret once: ${subscription.signingSecret}`);
	},
});

createSubscription(payload);
```

```csharp RefitClient.cs
using BookWorm.Chassis.Utilities.Configurations;
using BookWorm.Constants.Aspire;
using Refit;

public interface IOrderWebHooksClient
{
    [Post("/api/v1/webhooks/subscriptions")]
    Task<CreateWebhookSubscriptionResponse> CreateSubscriptionAsync(
        [Body] CreateSubscriptionRequest request,
        CancellationToken cancellationToken = default
    );
}

var created = await webHooksClient.CreateSubscriptionAsync(
    new CreateSubscriptionRequest(
        Name: "Fulfillment ERP",
        TargetUrl: "https://hooks.partner-erp.example/bookworm/orders",
        EventTypes: ["order.placed", "order.completed"],
        IsActive: true
    ),
    cancellationToken
);
```

</CodeGroup>

</Column>

</Columns>
