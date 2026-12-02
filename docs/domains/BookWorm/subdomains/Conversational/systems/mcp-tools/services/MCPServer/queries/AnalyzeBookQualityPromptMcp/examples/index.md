<Columns cols={2}>

<Column>

## 1. Request a Book Quality Classification Prompt

[[service|rating-api]] requests `analyze_book_quality` from **MCP Server** via `McpClient.GetPromptAsync` before invoking its rating classification model.

### Payload details

- `averageRating`: Mean rating score (`double`).
- `totalReviews`: Total count of reviews (`int32`).
- `reviewSummary`: Consolidated review summary string.

### Example arguments

```json
{
	"averageRating": 4.7,
	"totalReviews": 128,
	"reviewSummary": "Readers praise the clear architectural examples and production trade-off checklists, with minor notes on dense early chapters."
}
```

### Using this example

Returns a `GetPromptResult` whose `ToChatMessages().Single()` yields the formatted user prompt message.

</Column>

<Column>

<CodeGroup dropdown>

```csharp McpClient.cs
using ModelContextProtocol;
using ModelContextProtocol.Client;

var prompt = await mcpClient.GetPromptAsync(
    "analyze_book_quality",
    new Dictionary<string, object?>
    {
        ["averageRating"] = 4.7,
        ["totalReviews"] = 128,
        ["reviewSummary"] =
            "Readers praise the clear architectural examples and production trade-off checklists, with minor notes on dense early chapters.",
    },
    cancellationToken: cancellationToken
);

var message = prompt.ToChatMessages().Single();
```

</CodeGroup>

</Column>

</Columns>
