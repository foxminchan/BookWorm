<Columns cols={2}>

<Column>

## 1. List All Catalog Categories

[[agent|book-agent]] invokes `list_categories` on **MCP Server** to discover valid subject categories before narrowing a catalog search.

### Payload details

- Tool accepts no arguments.
- Response contains a camelCase JSON array of `Category` objects (`id`, `name`).

### Example response

```json
[
	{
		"id": "01960a1b-1111-7e4f-8a9b-0c1d2e3f4a01",
		"name": "Software Architecture"
	},
	{
		"id": "01960a1b-2222-7e4f-8a9b-0c1d2e3f4a02",
		"name": "Distributed Systems"
	}
]
```

### Using this example

Returns a `CallToolResult` containing the serialized `Category[]` JSON array.

</Column>

<Column>

<CodeGroup dropdown>

```csharp McpClient.cs
using ModelContextProtocol.Client;

var result = await mcpClient.CallToolAsync(
    "list_categories",
    arguments: null,
    cancellationToken: cancellationToken
);
```

</CodeGroup>

</Column>

</Columns>
