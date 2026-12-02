<Columns cols={2}>

<Column>

## 1. Start a Book Discovery Chat Turn over AG-UI

An authenticated storefront customer asks **Chat API** for book recommendations. The Next.js BFF proxies the request to `API_ENDPOINTS.chatting.agUi` using `HttpAgent` from `@ag-ui/client` with the customer's Entra ID bearer token.

### Payload details

- `threadId`: Persistent conversation thread UUID used to restore and save session state.
- `runId`: Unique UUID identifying this AG-UI run.
- `messages`: Ordered array containing the customer's `user` turn (`maxLength: 2000`).
- `context`: Optional storefront UI context injected into the agent system prompt.

### Example payload

```json
{
	"threadId": "01960b2a-4c1d-7a8e-9f0b-1234567890ab",
	"runId": "01960b2a-5d2e-7b9f-8e1c-2345678901cd",
	"messages": [
		{
			"id": "msg-01960b2a-0001",
			"role": "user",
			"content": "Can you recommend two pragmatic software architecture books under $50?"
		}
	],
	"context": [
		{
			"description": "Current storefront page",
			"value": "/catalog?category=software-architecture"
		}
	]
}
```

### Using this example

Returns `200 OK` (`text/event-stream`) streaming AG-UI lifecycle events (`RUN_STARTED`, `TEXT_MESSAGE_CONTENT`, `RUN_FINISHED`) with PII-screened, catalog-grounded recommendations.

</Column>

<Column>

<CodeGroup dropdown>

```typescript ag-ui-runtime.ts
import { HttpAgent } from "@ag-ui/client";
import { CopilotKitRuntime, createCopilotKitRuntimeHandler } from "@copilotkit/runtime/v2";
import { API_ENDPOINTS } from "@workspace/api-client/endpoints";

const createChatRuntime = (gatewayUrl: string, accessToken: string) => {
	const agUiUrl = `${gatewayUrl}${API_ENDPOINTS.chatting.agUi}`;

	return new CopilotKitRuntime({
		agents: {
			bookworm: new HttpAgent({
				url: agUiUrl,
				headers: { authorization: `Bearer ${accessToken}` },
			}),
		},
	});
};

// Mount the runtime handler inside the Storefront BFF route
const handler = createCopilotKitRuntimeHandler({
	runtime: createChatRuntime(process.env.NEXT_PUBLIC_GATEWAY_HTTPS!, accessToken),
	basePath: "/api/copilotkit",
});
```

</CodeGroup>

</Column>

</Columns>

---

<Columns cols={2}>

<Column>

## 2. Resume a Paused Route Disambiguation Turn

When intent routing confidence is below threshold, **Chat API** pauses the run and emits a `disambiguateRoute` tool call. The customer selects a route (`book`, `qa`, or `rating`) to resume the same `threadId`.

### Payload details

- `threadId`: Must match the paused conversation thread so the workflow restores the pending checkpoint.
- `runId`: New run UUID for the resume turn.
- `messages`: Includes the customer's plain-text selection (`"book"`) or a `tool` result matching the pending `disambiguateRoute` call.

### Example payload

```json
{
	"threadId": "01960b2a-4c1d-7a8e-9f0b-1234567890ab",
	"runId": "01960b2a-6e3f-7c0a-9f2d-3456789012ef",
	"messages": [
		{
			"id": "msg-01960b2a-0002",
			"role": "user",
			"content": "book"
		}
	]
}
```

### Using this example

Resumes the paused workflow on `book` and streams the specialist response over `text/event-stream`.

</Column>

<Column>

<CodeGroup dropdown>

```typescript ag-ui-resume.ts
import { HttpAgent } from "@ag-ui/client";
import { API_ENDPOINTS } from "@workspace/api-client/endpoints";

const agent = new HttpAgent({
	url: `${gatewayUrl}${API_ENDPOINTS.chatting.agUi}`,
	headers: { authorization: `Bearer ${accessToken}` },
	threadId: "01960b2a-4c1d-7a8e-9f0b-1234567890ab",
});

// Send plain-text route selection to resume the paused disambiguateRoute checkpoint
await agent.runAgent({
	runId: "01960b2a-6e3f-7c0a-9f2d-3456789012ef",
	messages: [
		{
			id: "msg-01960b2a-0002",
			role: "user",
			content: "book",
		},
	],
});
```

</CodeGroup>

</Column>

</Columns>
