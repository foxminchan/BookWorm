<Columns cols={2}>

<Column>

## 1. List Flagged Reviews

An administrator fetches reviews flagged by automated moderation across all books.

### Query parameters

- `Status`: Moderation status filter (defaults to `Flagged`).
- `PageIndex`: 1-based page number (defaults to `1`).
- `PageSize`: Number of items per page (defaults to `20`).

### Using this example

Returns `200 OK` with a JSON array of `FeedbackDto` items and `Pagination-Count` / `Link` headers.

</Column>

<Column>

```typescript api-client.ts
import ratingApiClient from "@workspace/api-client/rating/feedbacks";

const page = await ratingApiClient.listModerationQueue({
	status: "Flagged",
	pageIndex: 1,
	pageSize: 20,
});
```

</Column>

</Columns>
