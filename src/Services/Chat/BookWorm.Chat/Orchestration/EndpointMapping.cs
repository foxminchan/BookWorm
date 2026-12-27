using BookWorm.Constants.Other;
using Microsoft.Agents.AI.Hosting.AGUI.AspNetCore;

namespace BookWorm.Chat.Orchestration;

internal static class EndpointMapping
{
    extension(WebApplication app)
    {
        public void MapAgentsDiscovery()
        {
            app.MapAgentDiscovery("/agents")
                .WithSummary("Discover AI Agents")
                .WithDescription("List available AI agents and their discovery metadata")
                .RequireAuthorization(Authorization.Policies.Read)
                .RequirePerUserRateLimit();

            app.MapAGUIServer("/ag-ui", ctx =>
                {
                    var innerAgent = ctx.RequestServices.GetRequiredKeyedService<AIAgent>(
                        Workflows.Chat
                    );
                    return new AGUIWorkflowAgent(innerAgent);
                })
                .WithSummary("Interactive AI Agent")
                .WithDescription(
                    "Stream interactive chat responses from the BookWorm AI workflow using AG-UI"
                )
                .WithTags(nameof(Chat))
                .RequireAuthorization(Authorization.Policies.Customer)
                .RequirePerUserRateLimit()
                .DisableRequestTimeout();
        }
    }
}
