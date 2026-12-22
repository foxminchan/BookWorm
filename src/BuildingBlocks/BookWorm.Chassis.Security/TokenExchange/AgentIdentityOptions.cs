namespace BookWorm.Chassis.Security.TokenExchange;

public sealed class AgentIdentityOptions
{
    public const string ConfigurationSection = "AgentIdentities";

    public string? DefaultAgentId { get; set; }

    public Dictionary<string, string> Agents { get; } = [with(StringComparer.OrdinalIgnoreCase)];

    internal string? ResolveAgentId(string? key = null)
    {
        if (
            !string.IsNullOrWhiteSpace(key)
            && Agents.TryGetValue(key, out var agentId)
            && !string.IsNullOrWhiteSpace(agentId)
        )
        {
            return agentId;
        }

        return string.IsNullOrWhiteSpace(DefaultAgentId) ? null : DefaultAgentId;
    }
}
