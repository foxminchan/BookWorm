<Columns cols={2}>

<Column>

## 1. Export Filtered Books as CSV

A business user exports filtered catalog books between \$10 and \$50 as a downloadable `catalog.csv` report (`GET /catalog/api/v1/books/export`).

### Payload details

- Query parameters: `orderBy`, `isDescending`, `search`, `minPrice`, `maxPrice`, `categoryId`, `publisherId`, `authorIds`.
- Response headers: `Content-Type: text/csv; charset=utf-8`, `Content-Disposition: attachment; filename=catalog.csv`, `Cache-Control: no-store`, `X-Content-Type-Options: nosniff`.
- Safety cap: up to `50,000` rows streamed directly from PostgreSQL with UTF-8 BOM and formula-injection escaping (`CsvInjection.Escape`).

### Example response

```csv
Id,Name,Status,Price,PriceSale,Category,Publisher,Authors,AverageRating,TotalReviews
01965a1c-7b2e-7000-8000-000000000001,Clean Architecture,InStock,29.99,24.5,Software,Prentice Hall,Robert C. Martin,4.8,42
01965a1c-7b2e-7000-8000-000000000002,"'=HYPERLINK(""http://evil"")",OutOfStock,19.99,,Fiction,Acme,"Jane Doe; John Smith",4.2,7
```

### Using this example

Requires an Entra ID JWT satisfying the `business_user` policy. Returns `200 OK` with a streamed CSV body, `400 Bad Request` on invalid price ranges or UUIDs, `401`/`403` on auth errors, or `429 Too Many Requests` when rate-limited.

</Column>

<Column>

<CodeGroup dropdown>

```bash curl
curl -G "https://gateway.bookworm.local/catalog/api/v1/books/export" \
  -H "Authorization: Bearer <token>" \
  --data-urlencode "minPrice=10" \
  --data-urlencode "maxPrice=50" \
  --data-urlencode "isDescending=false" \
  -o catalog.csv
```

```typescript useCsvExport.ts
import { apiClient } from "@workspace/api-client/client";
import { API_ENDPOINTS } from "@workspace/api-client/endpoints";

const params = new URLSearchParams({
	minPrice: "10",
	maxPrice: "50",
	isDescending: "false",
});

const response = await apiClient
	.getKyInstance()
	.get(API_ENDPOINTS.catalog.books.export, { searchParams: params });
const blob = await response.blob();
```

</CodeGroup>

</Column>

</Columns>
