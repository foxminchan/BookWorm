using System.Diagnostics.CodeAnalysis;
using BookWorm.Chassis.AI.Agents;
using Microsoft.Agents.AI;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace BookWorm.Chassis.AI.Extensions;

public static class ActorFrameworkWebApplicationExtensions
{
    extension(IEndpointRouteBuilder endpoints)
    {
        /// <summary>
        ///     Maps an AI agent discovery endpoint for all keyed <see cref="AIAgent" /> registrations.
        /// </summary>
        /// <param name="path">The route prefix used for the discovery endpoint.</param>
        /// <returns>The <see cref="RouteGroupBuilder" /> for further endpoint configuration.</returns>
        /// <remarks>
        ///     Resolves keyed <see cref="AIAgent" /> registrations lazily per request so application startup
        ///     does not block on network-backed initialization such as MCP tool discovery.
        /// </remarks>
        public RouteGroupBuilder MapAgentDiscovery([StringSyntax("Route")] string path)
        {
            // Group discovery routes under the provided path.
            var routeGroup = endpoints.MapGroup(path);

            routeGroup
                .MapGet("/", Ok<List<AgentDiscoveryCard>> (HttpContext context) =>
                {
                    // Resolve keyed AI agents lazily on request so startup does not block on
                    // network-backed agent initialization (e.g. MCP tool discovery).
                    var registeredAIAgents = context.RequestServices.GetKeyedServices<AIAgent>(
                        KeyedService.AnyKey
                    );

                    // Project internal agent instances into a discovery-safe response model.
                    var results = registeredAIAgents
                        .Select(result => new AgentDiscoveryCard
                        {
                            Id = result.Id,
                            Name = result.Name ?? "Unnamed Agent",
                            Description = result.Description,
                        })
                        .ToList();

                    return TypedResults.Ok(results);
                })
                .Produces<List<AgentDiscoveryCard>>()
                .WithName("GetAgents");

            return routeGroup;
        }
    }
}
