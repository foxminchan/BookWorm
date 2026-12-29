<Columns cols={2}>

<Column>

## 1. List Registered Webhook Subscriptions

An admin lists partner webhook subscriptions with pagination (`GET /api/v1/webhooks/subscriptions`).

### Payload details

- `PageIndex`: Optional 1-based page number (default `1`).
- `PageSize`: Optional page size (default `20`).

### Using this example

Returns `200 OK` with an array of `WebhookSubscriptionDto` items and pagination headers.

</Column>

<Column>

<CodeGroup dropdown>

```typescript api-client.ts
import webhooksApiClient from "@workspace/api-client/ordering/webhooks";
import useWebhookSubscriptions from "@workspace/api-hooks/ordering/webhooks/useWebhookSubscriptions";

// 1. Direct @workspace/api-client call
const page = await webhooksApiClient.listSubscriptions({
	pageIndex: 1,
	pageSize: 20,
});

// 2. React / TanStack Query hook (@workspace/api-hooks)
const { data: subscriptions, isLoading } = useWebhookSubscriptions({
	pageIndex: 1,
	pageSize: 20,
});
```

```csharp RefitClient.cs
using Refit;

public interface IOrderWebHooksClient
{
    [Get("/api/v1/webhooks/subscriptions")]
    Task<IReadOnlyList<WebhookSubscriptionDto>> ListSubscriptionsAsync(
        [Query] int pageIndex = 1,
        [Query] int pageSize = 20,
        CancellationToken cancellationToken = default
    );
}

var subscriptions = await webHooksClient.ListSubscriptionsAsync(
    pageIndex: 1,
    pageSize: 20,
    cancellationToken
);
```

</CodeGroup>

</Column>

</Columns>
