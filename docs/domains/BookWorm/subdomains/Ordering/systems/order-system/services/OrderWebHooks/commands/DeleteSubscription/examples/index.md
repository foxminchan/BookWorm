<Columns cols={2}>

<Column>

## 1. Delete a Webhook Subscription

An admin permanently deletes a webhook subscription and its delivery logs (`DELETE /api/v1/webhooks/subscriptions/{id}`).

### Payload details

- `id`: Required subscription UUID passed as the route parameter.
- Request body: None.

### Using this example

Returns `204 No Content`.

</Column>

<Column>

<CodeGroup dropdown>

```typescript api-client.ts
import webhooksApiClient from "@workspace/api-client/ordering/webhooks";
import useDeleteWebhookSubscription from "@workspace/api-hooks/ordering/webhooks/useDeleteWebhookSubscription";

const id = "01960a1b-3c4d-7e00-8a9b-0c1d2e3f4a01";

// 1. Direct @workspace/api-client call
await webhooksApiClient.deleteSubscription(id);

// 2. React / TanStack Query hook (@workspace/api-hooks)
const { mutate: deleteSubscription } = useDeleteWebhookSubscription();
deleteSubscription(id);
```

```csharp RefitClient.cs
using Refit;

public interface IOrderWebHooksClient
{
    [Delete("/api/v1/webhooks/subscriptions/{id}")]
    Task DeleteSubscriptionAsync(Guid id, CancellationToken cancellationToken = default);
}

await webHooksClient.DeleteSubscriptionAsync(
    Guid.Parse("01960a1b-3c4d-7e00-8a9b-0c1d2e3f4a01"),
    cancellationToken
);
```

</CodeGroup>

</Column>

</Columns>
