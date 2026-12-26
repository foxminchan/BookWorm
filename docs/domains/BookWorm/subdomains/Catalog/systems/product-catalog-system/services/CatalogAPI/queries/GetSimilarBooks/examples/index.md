<Columns cols={2}>

<Column>

## 1. Fetch Similar Books for the Storefront Product Page

A storefront visitor opens the product page for _"The Left Hand of Darkness"_. The UI calls `GET /api/v1/books/{id}/similar?limit=4` to load the "You may also like" shelf.

### Payload details

- Returns an array of `BookDto` items from PostgreSQL (`catalog-database`). Qdrant (`catalog-vector`) determines the similarity order.
- Excludes the source book.
- Returns `[]` when `catalog-vector` contains no other similar books.

### Example response

```json
[
	{
		"id": "01960a1b-2c3d-7e4f-8a9b-0c1d2e3f4a21",
		"name": "The Dispossessed",
		"description": "An ambiguous utopia set across the twin worlds of Anarres and Urras.",
		"imageUrl": "https://cdn.bookworm.dev/catalog-blob/the-dispossessed.jpg",
		"price": 17.99,
		"priceSale": null,
		"status": "InStock",
		"category": {
			"id": "01960a1b-1000-7000-8a9b-0c1d2e3f4a01",
			"name": "Science Fiction"
		},
		"publisher": {
			"id": "01960a1b-2000-7000-8a9b-0c1d2e3f4a02",
			"name": "Ace Books"
		},
		"authors": [
			{
				"id": "01960a1b-3000-7000-8a9b-0c1d2e3f4a03",
				"name": "Ursula K. Le Guin"
			}
		],
		"averageRating": 4.7,
		"totalReviews": 19
	}
]
```

### Using this example

Returns `200 OK` with a `GetSimilarBooksResponse` JSON array. Returns `400 Bad Request` if `limit` is outside `1`–`20`. Returns `404 Not Found` if the source book does not exist.

</Column>

<Column>

<CodeGroup dropdown>

```csharp RefitClient.cs
using BookWorm.Constants.Aspire;
using Refit;

public interface ICatalogApiClient
{
    [Get("/api/v1/books/{id}/similar")]
    Task<IReadOnlyList<BookResponse>> GetSimilarBooksAsync(
        Guid id,
        [Query] int limit = 4,
        CancellationToken cancellationToken = default
    );
}

// Typed invocation
var similarBooks = await catalogApiClient.GetSimilarBooksAsync(
    Guid.Parse("01960a1b-2c3d-7e4f-8a9b-0c1d2e3f4a10"),
    limit: 4,
    cancellationToken
);
```

```typescript api-client.ts
import booksApiClient from "@workspace/api-client/catalog/books";
import useSimilarBooks from "@workspace/api-hooks/catalog/books/useSimilarBooks";

const bookId = "01960a1b-2c3d-7e4f-8a9b-0c1d2e3f4a10";

// 1. Direct @workspace/api-client (Ky) call
const similarBooks = await booksApiClient.similar(bookId, 4);

// 2. React / TanStack Query hook (@workspace/api-hooks)
const { data: recommendations, isLoading } = useSimilarBooks(bookId, 4);
```

</CodeGroup>

</Column>

</Columns>
