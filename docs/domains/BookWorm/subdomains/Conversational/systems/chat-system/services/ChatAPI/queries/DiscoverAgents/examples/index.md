<Columns cols={2}>

<Column>

## 1. List Registered Conversational Agents

An internal platform client or health diagnostic tool queries **Chat API** (`GET /agents`) to inspect the active conversational agents registered in the host.

### Payload details

- `[]`: Array of `AgentDiscoveryCard` objects serialized in camelCase JSON.
- `[].id`: Unique agent identifier (`book`, `qa`, `rating`).
- `[].name`: Display name of the registered agent.
- `[].description`: Optional capability summary (omitted when null).

### Example response

```json
[
	{
		"id": "book",
		"name": "Book Agent",
		"description": "Read-only conversational specialist for book discovery and recommendations."
	},
	{
		"id": "qa",
		"name": "QA Agent",
		"description": "Customer support and store-policy specialist."
	},
	{
		"id": "rating",
		"name": "Rating Agent",
		"description": "Remote A2A specialist for book review summaries and quality ratings."
	}
]
```

### Using this example

Returns `200 OK` with the JSON array of registered agent discovery cards.

</Column>

<Column>

<CodeGroup dropdown>

```csharp RefitClient.cs
using System.Net.Http.Json;
using BookWorm.Constants.Aspire;
using Refit;

public interface IChatDiscoveryClient
{
    [Get("/agents")]
    Task<IReadOnlyList<AgentDiscoveryCard>> DiscoverAgentsAsync(
        CancellationToken cancellationToken = default
    );
}

public sealed record AgentDiscoveryCard(
    string Id,
    string Name,
    string? Description = null
);

// DI registration following BookWorm.Chassis Refit pattern
builder.Services
    .AddRefitGeneratedClient<IChatDiscoveryClient>(settings, Services.Chatting)
    .ConfigureHttpClient(client => client.BaseAddress = new($"https+http://{Services.Chatting}"));

// Typed invocation
IReadOnlyList<AgentDiscoveryCard> agents = await chatDiscoveryClient.DiscoverAgentsAsync(
    cancellationToken
);
```

</CodeGroup>

</Column>

</Columns>
