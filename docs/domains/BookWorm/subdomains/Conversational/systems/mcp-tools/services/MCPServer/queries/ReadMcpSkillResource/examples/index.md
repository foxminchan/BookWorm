<Columns cols={2}>

<Column>

## 1. Read the Store Policies Skill Resource

[[agent|qa-agent]] reads `skill://store-policies/SKILL.md` from **MCP Server** via `McpClient.ReadResourceAsync` to ground customer support answers in approved store policies.

### Payload details

- `uri`: Required `skill://` URI from `resources/list`.

### Example arguments

```json
{
	"uri": "skill://store-policies/SKILL.md"
}
```

### Using this example

Returns a `ReadResourceResult` containing the Markdown skill instructions and references.

</Column>

<Column>

<CodeGroup dropdown>

```csharp McpClient.cs
using ModelContextProtocol.Client;

var resource = await mcpClient.ReadResourceAsync(
    "skill://store-policies/SKILL.md",
    cancellationToken: cancellationToken
);
```

</CodeGroup>

</Column>

</Columns>
