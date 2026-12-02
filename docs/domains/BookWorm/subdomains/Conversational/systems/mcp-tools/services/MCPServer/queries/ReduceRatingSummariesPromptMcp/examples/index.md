<Columns cols={2}>

<Column>

## 1. Merge Partial Review Summaries

[[service|rating-api]] requests `reduce_rating_summaries` from **MCP Server** during the reduce phase of multi-batch review summarization.

### Payload details

- `partialSummaries`: Required text block containing batch summaries.
- `assessmentFeedback`: Optional quality-gate feedback for refinement passes.

### Example arguments

```json
{
	"partialSummaries": "Batch 1: Readers highlight practical DDD patterns. Batch 2: Strong coverage of event-driven boundaries.",
	"assessmentFeedback": null
}
```

### Using this example

Returns a `GetPromptResult` containing the formatted reduction `ChatMessage`.

</Column>

<Column>

<CodeGroup dropdown>

```csharp McpClient.cs
using ModelContextProtocol;
using ModelContextProtocol.Client;

var prompt = await mcpClient.GetPromptAsync(
    "reduce_rating_summaries",
    new Dictionary<string, object?>
    {
        ["partialSummaries"] =
            "Batch 1: Readers highlight practical DDD patterns. Batch 2: Strong coverage of event-driven boundaries.",
        ["assessmentFeedback"] = null,
    },
    cancellationToken: cancellationToken
);

var message = prompt.ToChatMessages().Single();
```

</CodeGroup>

</Column>

</Columns>
