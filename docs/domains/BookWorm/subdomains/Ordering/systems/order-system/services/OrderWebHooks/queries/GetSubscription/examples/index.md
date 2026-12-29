<Columns cols={2}>

<Column>

## 1. Retrieve a Webhook Subscription

An admin fetches a single webhook subscription's configuration and rotation status (`GET /api/v1/webhooks/subscriptions/{id}`).

### Payload details

- `id`: Required subscription UUID passed as the route parameter.

### Using this example

Returns `200 OK` with `WebhookSubscriptionDto` (masked secret) or `404 Not Found`.

</Column>

<Column>

<CodeGroup dropdown>

```typescript api-client.ts
import webhooksApiClient from "@workspace/api-client/ordering/webhooks";
import useWebhookSubscription from "@workspace/api-hooks/ordering/webhooks/useWebhookSubscription";

const id = "01960a1b-3c4d-7e00-8a9b-0c1d2e3f4a01";

// 1. Direct @workspace/api-client call
const subscription = await webhooksApiClient.getSubscription(id);

// 2. React / TanStack Query hook (@workspace/api-hooks)
const { data, isLoading } = useWebhookSubscription(id);
```

```csharp RefitClient.cs
using Refit;

public interface IOrderWebHooksClient
{
    [Get("/api/v1/webhooks/subscriptions/{id}")]
    Task<WebhookSubscriptionDto> GetSubscriptionAsync(
        Guid id,
        CancellationToken cancellationToken = default
    );
}

var subscription = await webHooksClient.GetSubscriptionAsync(
    Guid.Parse("01960a1b-3c4d-7e00-8a9b-0c1d2e3f4a01"),
    cancellationToken
);
```

</CodeGroup>

</Column>

</Columns>
