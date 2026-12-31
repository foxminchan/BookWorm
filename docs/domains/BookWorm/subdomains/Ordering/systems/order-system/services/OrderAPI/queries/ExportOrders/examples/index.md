<Columns cols={2}>

<Column>

## 1. Export Filtered Orders as CSV

An administrator exports completed orders for a UTC date range as a downloadable `orders.csv` report (`GET /ordering/api/v1/orders/export`).

### Payload details

- Query parameters: `status`, `buyerId`, `fromDate`, `toDate`.
- Response headers: `Content-Type: text/csv; charset=utf-8`, `Content-Disposition: attachment; filename=orders.csv`, `Cache-Control: no-store`, `X-Content-Type-Options: nosniff`.
- Safety cap: up to `50,000` rows streamed directly from PostgreSQL with UTF-8 BOM and formula-injection escaping (`CsvInjection.Escape`).

### Example response

```csv
Id,Date,Status,Total
01965a1c-7b2e-7000-8000-000000000101,12/31/2026 10:30:00,Completed,123.45
01965a1c-7b2e-7000-8000-000000000102,12/30/2026 08:15:00,Completed,49.99
```

### Using this example

Requires an Entra ID JWT satisfying the `admin` policy. Returns `200 OK` with a streamed CSV body, `400 Bad Request` on invalid status/UUID/date ranges, `401`/`403` on auth errors, or `429 Too Many Requests` when rate-limited.

</Column>

<Column>

<CodeGroup dropdown>

```bash curl
curl -G "https://gateway.bookworm.local/ordering/api/v1/orders/export" \
  -H "Authorization: Bearer <token>" \
  --data-urlencode "status=Completed" \
  --data-urlencode "fromDate=2026-01-01T00:00:00Z" \
  --data-urlencode "toDate=2026-12-31T23:59:59Z" \
  -o orders.csv
```

```typescript useCsvExport.ts
import { apiClient } from "@workspace/api-client/client";
import { API_ENDPOINTS } from "@workspace/api-client/endpoints";

const params = new URLSearchParams({
	status: "Completed",
	fromDate: "2026-01-01T00:00:00Z",
	toDate: "2026-12-31T23:59:59Z",
});

const response = await apiClient
	.getKyInstance()
	.get(API_ENDPOINTS.ordering.orders.export, { searchParams: params });
const blob = await response.blob();
```

</CodeGroup>

</Column>

</Columns>
