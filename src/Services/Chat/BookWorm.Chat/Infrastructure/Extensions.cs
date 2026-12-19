using BookWorm.Chassis.AI.Presidio;
using BookWorm.Chassis.Utilities.Configurations;
using BookWorm.Chat.Infrastructure.Governance;
using BookWorm.Chat.Orchestration.Executors.Validation;

namespace BookWorm.Chat.Infrastructure;

internal static class Extensions
{
    extension(IHostApplicationBuilder builder)
    {
        public void AddAIInfrastructure()
        {
            var services = builder.Services;

            builder.Configure<ChatHarnessOptions>(ChatHarnessOptions.ConfigurationSection);

            builder.AddAIProject().WithLlmModels().WithDecisionModels().WithAITelemetry();
            builder.AddPresidio();
            builder.AddMcpClient(Services.McpTools);

            services.AddSingleton<IPromptSafetyEvaluator, GovernancePromptSafetyEvaluator>();
            services.AddSingleton<PromptValidationService>();

            services.AddAGUIServer();
        }
    }
}
