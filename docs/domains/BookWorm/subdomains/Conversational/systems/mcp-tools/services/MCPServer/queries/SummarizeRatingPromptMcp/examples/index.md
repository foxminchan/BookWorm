<Columns cols={2}>

<Column>

## 1. Request a Review Summarization Prompt

[[service|rating-api]] requests `summarize_rating` from **MCP Server** via `McpClient.GetPromptAsync` when summarizing a batch of customer reviews.

### Payload details

- `content`: Required raw review text block.

### Example arguments

```json
{
	"content": "Rating 5/5: Clear explanations of bounded contexts. Rating 4/5: Great diagrams and practical examples."
}
```

### Using this example

Returns a `GetPromptResult` containing the formatted summarization `ChatMessage`.

</Column>

<Column>

<CodeGroup dropdown>

```csharp McpClient.cs
using ModelContextProtocol;
using ModelContextProtocol.Client;

var prompt = await mcpClient.GetPromptAsync(
    "summarize_rating",
    new Dictionary<string, object?>
    {
        ["content"] =
            "Rating 5/5: Clear explanations of bounded contexts. Rating 4/5: Great diagrams and practical examples.",
    },
    cancellationToken: cancellationToken
);

var message = prompt.ToChatMessages().Single();
```

</CodeGroup>

</Column>

</Columns>
