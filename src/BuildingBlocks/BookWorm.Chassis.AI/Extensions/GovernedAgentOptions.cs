using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using ModelContextProtocol.Client;

namespace BookWorm.Chassis.AI.Extensions;

public sealed record GovernedAgentOptions
{
    public McpClient? McpClient { get; init; }
    public bool IncludeDeclaredMcpTools { get; init; }
    public bool AllowMcpSkills { get; init; }
    public IReadOnlySet<string>? SkillNames { get; init; }
    public AgentMcpSkillsSourceOptions? McpSkillsOptions { get; init; }
    public IEnumerable<AITool>? AdditionalTools { get; init; }
    public IEnumerable<AIContextProvider>? AdditionalContextProviders { get; init; }
    public IReadOnlySet<string>? ApprovalRequiredToolNames { get; init; }
    public ToolApprovalAgentOptions? ToolApprovalOptions { get; init; }
    public bool AllowConcurrentInvocation { get; init; }
    public bool PersistPartialMessagesOnCancellation { get; init; }
    public bool UseProvidedChatClientAsIs { get; init; }
    public Func<AIAgent, AIAgent>? ConfigureAgent { get; init; }
}
