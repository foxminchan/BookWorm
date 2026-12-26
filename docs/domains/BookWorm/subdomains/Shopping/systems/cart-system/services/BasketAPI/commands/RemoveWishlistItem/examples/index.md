<Columns cols={2}>

<Column>

## 1. Remove a Book from the Authenticated Shopper's Wishlist

An authenticated shopper removes a saved book from the `/wishlist` page or toggles **Saved** off on the book detail page.

### Payload details

- Path parameter: `bookId` (UUID string).
- Request body: Empty.

### Using this example

Returns `204 No Content` when the service removes the book, or `404 Not Found` if the wishlist does not contain the book.

</Column>

<Column>

<CodeGroup dropdown>

```csharp RefitClient.cs
using BookWorm.Chassis.Utilities.Configurations;
using BookWorm.Constants.Aspire;
using Refit;

public interface IWishlistApiClient
{
    [Delete("/api/v1/baskets/wishlist/items/{bookId}")]
    Task RemoveWishlistItemAsync(Guid bookId, CancellationToken cancellationToken = default);
}

await wishlistApiClient.RemoveWishlistItemAsync(bookId, cancellationToken);
```

```typescript api-client.ts
import wishlistApiClient from "@workspace/api-client/basket/wishlist";
import useRemoveFromWishlist from "@workspace/api-hooks/basket/useRemoveFromWishlist";

// 1. Direct @workspace/api-client (Ky) call
await wishlistApiClient.remove("01960a1b-2c3d-7e4f-8a9b-0c1d2e3f4a10");

// 2. React / TanStack Query hook (@workspace/api-hooks)
const { mutate: removeFromWishlist, isPending } = useRemoveFromWishlist();
removeFromWishlist("01960a1b-2c3d-7e4f-8a9b-0c1d2e3f4a10");
```

</CodeGroup>

</Column>

</Columns>
