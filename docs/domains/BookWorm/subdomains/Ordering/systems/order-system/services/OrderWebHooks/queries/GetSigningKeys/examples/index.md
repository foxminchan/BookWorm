<Columns cols={2}>

<Column>

## 1. Fetch Active Public Signing Keys

A partner webhook receiver fetches the active `whpk_` Ed25519 public keys (`GET /api/v1/webhooks/signing-keys`) to verify Standard Webhooks `v2a` signatures without sharing symmetric secrets.

### Response details

- `publicKeys`: Ordered newest first for zero-downtime key rotation.
- `signatureVersions`: Indicates whether outbound deliveries include `v1`, `v2a`, or both (`v1 v2a`).
- Private `whsk_` keys are never returned.

</Column>

<Column>

<CodeGroup dropdown>

```bash curl.sh
curl -sS https://api.bookworm.example/ordering-webhooks/api/v1/webhooks/signing-keys
```

```csharp VerifyV2a.cs
using System.Net;
using StandardWebhooks;

var verifier = new WebhookAsymmetric(
    endpointId: subscriptionId.ToString(),
    publicKeys: signingKeys.PublicKeys
);

verifier.Verify(rawRequestBody, headers);
```

</CodeGroup>

</Column>

</Columns>
