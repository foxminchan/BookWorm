<Columns cols={2}>

<Column>

## 1. Reject a Flagged Review

An administrator rejects a flagged review so it remains hidden from the storefront.

### Payload details

- `id`: Required feedback UUID passed as the route parameter (`/api/v1/feedbacks/{id}/reject`).
- `bookId`: Optional query parameter used as the Cosmos DB partition key to scope the lookup.
- `reason`: Optional string explaining why the administrator rejected the review.

### Using this example

Returns `204 No Content`, transitions the review to `Rejected`, invalidates caches, and publishes `FeedbackDeletedIntegrationEvent` only if the review was previously `Approved`.

</Column>

<Column>

```typescript api-client.ts
import ratingApiClient from "@workspace/api-client/rating/feedbacks";

await ratingApiClient.reject({
	id: "01960a1b-5e6f-7a01-8a9b-0c1d2e3f4c01",
	bookId: "01960a1b-5e6f-7a01-8a9b-0c1d2e3f4b99",
	reason: "Confirmed promotional spam.",
});
```

</Column>

</Columns>
