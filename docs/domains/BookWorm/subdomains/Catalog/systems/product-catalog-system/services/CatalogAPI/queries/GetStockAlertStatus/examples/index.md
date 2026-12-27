<Columns cols={2}>

<Column>

## 1. Check Back-in-Stock Alert Status

The storefront product page checks whether the signed-in customer already has a pending restock alert for a book (`GET /api/v1/books/{id}/stock-alert`).

### Payload details

- `id`: Required book UUID passed as the route parameter.
- The service reads subscriber identity (`userId`) from the Entra ID access token.

### Example response

```json
{
	"isSubscribed": true
}
```

### Using this example

Returns `200 OK` with a `StockAlertStatusDto` payload. Returns `isSubscribed: false` when no alert exists or Catalog already sent a notification for the alert.

</Column>

<Column>

<CodeGroup dropdown>

```csharp RefitClient.cs
using Refit;

public sealed record StockAlertStatusResponse(bool IsSubscribed);

public interface ICatalogApiClient
{
    [Get("/api/v1/books/{id}/stock-alert")]
    Task<StockAlertStatusResponse> GetStockAlertStatusAsync(
        Guid id,
        CancellationToken cancellationToken = default
    );
}

// Typed invocation
var status = await catalogApiClient.GetStockAlertStatusAsync(
    Guid.Parse("01960a1b-2c3d-7e4f-8a9b-0c1d2e3f4a10"),
    cancellationToken
);
```

```bash curl
curl -X GET \
  "https://<gateway>/catalog/api/v1/books/01960a1b-2c3d-7e4f-8a9b-0c1d2e3f4a10/stock-alert" \
  -H "Authorization: Bearer <access-token>"
```

</CodeGroup>

</Column>

</Columns>
