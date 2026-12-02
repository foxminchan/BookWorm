<Columns cols={2}>

<Column>

## 1. Build a Structured Book Recommendation Prompt

An AI client requests `recommend_books` from **MCP Server** with reader preferences to structure a catalog-grounded recommendation turn.

### Payload details

- `genre`: Optional target category or subject.
- `priceRange`: Optional budget constraint.
- `preferredAuthors`: Optional author names.
- `readerProfile`: Optional reader experience level.

### Example arguments

```json
{
	"genre": "Software Architecture",
	"priceRange": "under $50",
	"preferredAuthors": "Eric Evans",
	"readerProfile": "Senior backend engineer building distributed systems"
}
```

### Using this example

Returns a `GetPromptResult` containing the formatted recommendation `ChatMessage`.

</Column>

<Column>

<CodeGroup dropdown>

```csharp McpClient.cs
using ModelContextProtocol;
using ModelContextProtocol.Client;

var prompt = await mcpClient.GetPromptAsync(
    "recommend_books",
    new Dictionary<string, object?>
    {
        ["genre"] = "Software Architecture",
        ["priceRange"] = "under $50",
        ["preferredAuthors"] = "Eric Evans",
        ["readerProfile"] = "Senior backend engineer building distributed systems",
    },
    cancellationToken: cancellationToken
);

var message = prompt.ToChatMessages().Single();
```

</CodeGroup>

</Column>

</Columns>
