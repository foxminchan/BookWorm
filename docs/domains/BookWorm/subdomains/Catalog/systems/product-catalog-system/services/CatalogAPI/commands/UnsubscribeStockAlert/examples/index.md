<Columns cols={2}>

<Column>

## 1. Unsubscribe from a Back-in-Stock Alert

An authenticated storefront customer cancels their restock alert for a book (`DELETE /api/v1/books/{id}/stock-alert`).

### Payload details

- `id`: Required book UUID passed as the route parameter.
- Request body: None. The service reads subscriber identity (`userId`) from the Entra ID access token.

### Using this example

Returns `204 No Content` and removes the matching `stock_alerts` record from PostgreSQL (`catalog-database`). Calling it when no alert exists is a no-op and still returns `204 No Content`.

</Column>

<Column>

<CodeGroup dropdown>

```csharp RefitClient.cs
using Refit;

public interface ICatalogApiClient
{
    [Delete("/api/v1/books/{id}/stock-alert")]
    Task UnsubscribeStockAlertAsync(Guid id, CancellationToken cancellationToken = default);
}

// Typed invocation
await catalogApiClient.UnsubscribeStockAlertAsync(
    Guid.Parse("01960a1b-2c3d-7e4f-8a9b-0c1d2e3f4a10"),
    cancellationToken
);
```

```bash curl
curl -X DELETE \
  "https://<gateway>/catalog/api/v1/books/01960a1b-2c3d-7e4f-8a9b-0c1d2e3f4a10/stock-alert" \
  -H "Authorization: Bearer <access-token>"
```

</CodeGroup>

</Column>

</Columns>
