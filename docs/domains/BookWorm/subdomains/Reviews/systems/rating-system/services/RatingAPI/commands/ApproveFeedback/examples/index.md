<Columns cols={2}>

<Column>

## 1. Approve a Flagged Review

An administrator approves a pending or flagged feedback record from the Backoffice moderation queue.

### Payload details

- `id`: Required feedback UUID passed as the route parameter (`/api/v1/feedbacks/{id}/approve`).
- `bookId`: Optional query parameter used as the Cosmos DB partition key to scope the lookup.
- Request body: None (`additionalProperties: false` in `schema.json`).

### Using this example

Returns `204 No Content`, transitions the review to `Approved`, clears `moderationReason`, invalidates caches, and publishes `FeedbackCreatedIntegrationEvent`.

</Column>

<Column>

```typescript api-client.ts
import ratingApiClient from "@workspace/api-client/rating/feedbacks";

await ratingApiClient.approve({
	id: "01960a1b-5e6f-7a01-8a9b-0c1d2e3f4c01",
	bookId: "01960a1b-5e6f-7a01-8a9b-0c1d2e3f4b99",
});
```

</Column>

</Columns>
