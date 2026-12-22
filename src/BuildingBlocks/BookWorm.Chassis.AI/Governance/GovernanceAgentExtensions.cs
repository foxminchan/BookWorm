using AgentGovernance;
using AgentGovernance.Extensions.Microsoft.Agents;
using Microsoft.Agents.AI;
using Microsoft.Extensions.DependencyInjection;

namespace BookWorm.Chassis.AI.Governance;

public static class GovernanceAgentExtensions
{
    extension(AIAgent agent)
    {
        internal AIAgent WithAgentGovernance(IServiceProvider services, string agentName)
        {
            return agent.WithGovernance(
                services.GetRequiredService<GovernanceKernel>(),
                new()
                {
                    DefaultAgentId = $"did:mesh:bookworm:{agentName}",
                    AgentIdResolver = (_, _) => $"did:mesh:bookworm:{agentName}",
                    EnableFunctionMiddleware = true,
                }
            );
        }
    }
}
