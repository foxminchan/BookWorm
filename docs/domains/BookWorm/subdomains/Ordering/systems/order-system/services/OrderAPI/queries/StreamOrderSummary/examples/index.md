<Columns cols={2}>

<Column>

## 1. Stream Latest Order Summary View

An administrator retrieves the latest projected `OrderSummaryView` directly from PostgreSQL (`GET /api/v1/orders/{id}/summary/stream`).

### Example response

```json
{
	"id": "01960a1b-3c4d-7e00-8a9b-0c1d2e3f4a99",
	"status": "Completed",
	"totalPrice": 59.98,
	"version": 2
}
```

### Using this example

Returns `200 OK` with an `ETag` header derived from the stream version, `304 Not Modified` when `If-None-Match` matches, or `404 Not Found` if no event stream exists.

</Column>

<Column>

```typescript api-client.ts
import ordersApiClient from "@workspace/api-client/ordering/orders";
import useOrderSummary from "@workspace/api-hooks/ordering/orders/useOrderSummary";

const orderId = "01960a1b-3c4d-7e00-8a9b-0c1d2e3f4a99";

// 1. Direct @workspace/api-client call (routes latest reads to /summary/stream)
const summary = await ordersApiClient.getSummary(orderId);

// 2. React / TanStack Query hook with ETag revalidation
const { data, etag } = useOrderSummary(orderId);
```

</Column>

</Columns>
