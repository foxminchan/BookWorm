<Columns cols={2}>

<Column>

## 1. Rotate Signing Secret with a 24-Hour Grace Period

An admin rotates a subscription's HMAC-SHA256 signing secret while allowing the partner 24 hours to switch keys (`POST /api/v1/webhooks/subscriptions/{id}/rotate-secret`).

### Payload details

- `id`: Required subscription UUID passed as the route parameter.
- `gracePeriodHours`: Optional integer `0..168` (`0` revokes the previous secret immediately).

### Using this example

Returns `200 OK` with `RotateWebhookSecretResponse` containing the new one-time `signingSecret` and `previousSecretExpiresAt`.

</Column>

<Column>

<CodeGroup dropdown>

```typescript api-client.ts
import webhooksApiClient from "@workspace/api-client/ordering/webhooks";
import useRotateWebhookSecret from "@workspace/api-hooks/ordering/webhooks/useRotateWebhookSecret";

const id = "01960a1b-3c4d-7e00-8a9b-0c1d2e3f4a01";

// 1. Direct @workspace/api-client call
const rotated = await webhooksApiClient.rotateSecret(id, {
	gracePeriodHours: 24,
});

// 2. React / TanStack Query hook (@workspace/api-hooks)
const { mutate: rotateSecret } = useRotateWebhookSecret();
rotateSecret({ id, body: { gracePeriodHours: 24 } });
```

```csharp RefitClient.cs
using Refit;

public interface IOrderWebHooksClient
{
    [Post("/api/v1/webhooks/subscriptions/{id}/rotate-secret")]
    Task<RotateWebhookSecretResponse> RotateSecretAsync(
        Guid id,
        [Body] RotateSecretRequest? request = null,
        CancellationToken cancellationToken = default
    );
}

var rotated = await webHooksClient.RotateSecretAsync(
    Guid.Parse("01960a1b-3c4d-7e00-8a9b-0c1d2e3f4a01"),
    new RotateSecretRequest(GracePeriodHours: 24),
    cancellationToken
);
```

</CodeGroup>

</Column>

</Columns>
