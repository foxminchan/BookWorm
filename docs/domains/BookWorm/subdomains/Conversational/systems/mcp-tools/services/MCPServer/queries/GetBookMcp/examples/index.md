<Columns cols={2}>

<Column>

## 1. Retrieve Full Details for a Known Book

[[agent|book-agent]] invokes `get_book` on **MCP Server** after resolving a book UUID so it can quote exact pricing, authors, and rating counts.

### Payload details

- `id`: Required UUID string of the target book in **Catalog API**.

### Example arguments

```json
{
	"id": "01960a1b-2c3d-7e4f-8a9b-0c1d2e3f4a10"
}
```

### Using this example

Returns a `CallToolResult` containing the camelCase JSON `Book` object, or a not-found guidance message if the UUID does not exist.

</Column>

<Column>

<CodeGroup dropdown>

```csharp McpClient.cs
using ModelContextProtocol.Client;

var result = await mcpClient.CallToolAsync(
    "get_book",
    new Dictionary<string, object?>
    {
        ["id"] = Guid.Parse("01960a1b-2c3d-7e4f-8a9b-0c1d2e3f4a10"),
    },
    cancellationToken: cancellationToken
);
```

</CodeGroup>

</Column>

</Columns>
