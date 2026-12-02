<Columns cols={2}>

<Column>

## 1. Search the Catalog by Book Topic

[[agent|book-agent]] invokes `search_catalog` on **MCP Server** via `McpClient` to ground a customer's topic request in live catalog inventory.

### Payload details

- `description`: Required search query passed to **Catalog API** over gRPC.

### Example arguments

```json
{
	"description": "domain-driven design distributed systems"
}
```

### Using this example

Returns a `CallToolResult` containing a camelCase JSON array of matching `Book` objects with pricing, category, publisher, authors, and rating summary.

</Column>

<Column>

<CodeGroup dropdown>

```csharp McpClient.cs
using ModelContextProtocol.Client;

// Resolve DI-registered McpClient configured with Entra OBO token exchange
var result = await mcpClient.CallToolAsync(
    "search_catalog",
    new Dictionary<string, object?>
    {
        ["description"] = "domain-driven design distributed systems",
    },
    cancellationToken: cancellationToken
);
```

</CodeGroup>

</Column>

</Columns>
