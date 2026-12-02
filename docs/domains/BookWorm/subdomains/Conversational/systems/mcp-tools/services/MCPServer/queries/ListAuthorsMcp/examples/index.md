<Columns cols={2}>

<Column>

## 1. List All Catalog Authors

[[agent|book-agent]] invokes `list_authors` on **MCP Server** to verify author spellings or list available writers in the catalog.

### Payload details

- Tool accepts no arguments.
- Response contains a camelCase JSON array of `Author` objects (`id`, `name`).

### Example response

```json
[
	{
		"id": "01960a1b-3333-7e4f-8a9b-0c1d2e3f4a03",
		"name": "Eric Evans"
	},
	{
		"id": "01960a1b-4444-7e4f-8a9b-0c1d2e3f4a04",
		"name": "Martin Kleppmann"
	}
]
```

### Using this example

Returns a `CallToolResult` containing the serialized `Author[]` JSON array.

</Column>

<Column>

<CodeGroup dropdown>

```csharp McpClient.cs
using ModelContextProtocol.Client;

var result = await mcpClient.CallToolAsync(
    "list_authors",
    arguments: null,
    cancellationToken: cancellationToken
);
```

</CodeGroup>

</Column>

</Columns>
