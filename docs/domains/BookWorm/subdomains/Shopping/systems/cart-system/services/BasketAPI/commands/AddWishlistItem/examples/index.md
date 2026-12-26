<Columns cols={2}>

<Column>

## 1. Save a Book to the Authenticated Shopper's Wishlist

An authenticated shopper clicks **Save** on a book detail page. The service resolves the wishlist owner from the Entra ID JWT claim, validates the book against Catalog, and stores it under `wishlist:{userId}` in Redis.

### Payload details

- Path parameter: `bookId` (UUID string).
- Request body: Empty.

### Using this example

Returns `204 No Content`. Calling the endpoint again for the same `bookId` is a no-op and still returns `204 No Content`.

</Column>

<Column>

<CodeGroup dropdown>

```csharp RefitClient.cs
using BookWorm.Chassis.Utilities.Configurations;
using BookWorm.Constants.Aspire;
using Refit;

public interface IWishlistApiClient
{
    [Put("/api/v1/baskets/wishlist/items/{bookId}")]
    Task AddWishlistItemAsync(Guid bookId, CancellationToken cancellationToken = default);
}

await wishlistApiClient.AddWishlistItemAsync(bookId, cancellationToken);
```

```typescript api-client.ts
import wishlistApiClient from "@workspace/api-client/basket/wishlist";
import useAddToWishlist from "@workspace/api-hooks/basket/useAddToWishlist";

// 1. Direct @workspace/api-client (Ky) call
await wishlistApiClient.add("01960a1b-2c3d-7e4f-8a9b-0c1d2e3f4a10");

// 2. React / TanStack Query hook (@workspace/api-hooks)
const { mutate: addToWishlist, isPending } = useAddToWishlist();
addToWishlist("01960a1b-2c3d-7e4f-8a9b-0c1d2e3f4a10");
```

</CodeGroup>

</Column>

</Columns>
