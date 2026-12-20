using BookWorm.Chassis.AI.Extensions;
using BookWorm.Chassis.AI.Presidio;
using BookWorm.Rating.Agents;

namespace BookWorm.Rating.Infrastructure.AI;

internal static class Extensions
{
    extension(IHostApplicationBuilder builder)
    {
        public void AddAIInfrastructure()
        {
            var services = builder.Services;

            builder.AddAIProject().WithLlmModels().WithDecisionModels().WithAITelemetry();
            builder.AddPresidio();

            builder.AddMcpClient(Services.McpTools);

            services.UseAgentIsolation();

            builder.AddRatingAgent();
        }
    }
}
