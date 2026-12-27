<Columns cols={2}>

<Column>

## 1. Subscribe to a Back-in-Stock Alert

An authenticated storefront customer opens an out-of-stock book page and clicks **Notify me when back in stock** (`PUT /api/v1/books/{id}/stock-alert`).

### Payload details

- `id`: Required UUID of an out-of-stock book passed as the route parameter.
- Request body: None. The service reads subscriber identity (`userId`, `fullName`, `email`) from the Entra ID access token.

### Using this example

Returns `204 No Content` and creates (or reactivates) a pending alert in PostgreSQL (`catalog-database`). Repeating the call while an alert is already pending is a no-op. Returns `400 Bad Request` if the book is already `InStock` or the token lacks an email claim. Returns `404 Not Found` if the book does not exist.

</Column>

<Column>

<CodeGroup dropdown>

```csharp RefitClient.cs
using Refit;

public interface ICatalogApiClient
{
    [Put("/api/v1/books/{id}/stock-alert")]
    Task SubscribeStockAlertAsync(Guid id, CancellationToken cancellationToken = default);
}

// Typed invocation
await catalogApiClient.SubscribeStockAlertAsync(
    Guid.Parse("01960a1b-2c3d-7e4f-8a9b-0c1d2e3f4a10"),
    cancellationToken
);
```

```bash curl
curl -X PUT \
  "https://<gateway>/catalog/api/v1/books/01960a1b-2c3d-7e4f-8a9b-0c1d2e3f4a10/stock-alert" \
  -H "Authorization: Bearer <access-token>"
```

</CodeGroup>

</Column>

</Columns>
