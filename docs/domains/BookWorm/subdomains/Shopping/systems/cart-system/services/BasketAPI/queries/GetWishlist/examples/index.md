<Columns cols={2}>

<Column>

## 1. Retrieve the Authenticated Shopper's Wishlist

An authenticated shopper opens `/wishlist`. **Basket API** loads saved books from Redis ordered newest-first and enriches each entry with current title, regular price, and sale price via **Catalog API** gRPC.

### Example response

```json
{
	"items": [
		{
			"id": "01960a1b-2c3d-7e4f-8a9b-0c1d2e3f4a10",
			"addedAt": "2026-12-26T08:00:00Z",
			"name": "The Left Hand of Darkness",
			"price": 18.99,
			"priceSale": 14.99
		}
	]
}
```

### Using this example

Returns `200 OK` with `WishlistDto` (or `{ "items": [] }` if the shopper has not saved any books).

</Column>

<Column>

<CodeGroup dropdown>

```csharp RefitClient.cs
using Refit;

public interface IWishlistApiClient
{
    [Get("/api/v1/baskets/wishlist")]
    Task<WishlistResponse> GetWishlistAsync(CancellationToken cancellationToken = default);
}

public sealed record WishlistItemResponse(
    string Id,
    DateTime AddedAt,
    string? Name,
    double Price,
    double? PriceSale
);

public sealed record WishlistResponse(IReadOnlyList<WishlistItemResponse> Items);

var wishlist = await wishlistApiClient.GetWishlistAsync(cancellationToken);
```

```typescript api-client.ts
import wishlistApiClient from "@workspace/api-client/basket/wishlist";
import useWishlist from "@workspace/api-hooks/basket/useWishlist";

// 1. Direct @workspace/api-client (Ky) call
const wishlist = await wishlistApiClient.get();

// 2. React / TanStack Query hook (@workspace/api-hooks)
const { data: wishlistData, isLoading } = useWishlist();
```

</CodeGroup>

</Column>

</Columns>
