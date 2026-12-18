using A2A;
using BookWorm.Chassis.AI.Compaction;
using BookWorm.Chassis.AI.Extensions;
using BookWorm.Chassis.AI.Governance;
using BookWorm.Chassis.AI.Presidio;
using BookWorm.Constants.Other;
using BookWorm.Rating.Tools;
using Microsoft.Agents.AI.Hosting;
using ModelContextProtocol.Client;

namespace BookWorm.Rating.Infrastructure.AI;

internal static class Extensions
{
    private const string DefinitionFile = "Agents/rating-agent.yaml";

    private static readonly CompactionPipelineOptions _ratingCompactionOptions = new()
    {
        ToolResultMessageThreshold = 20,
        SummarizationTokenThreshold = 3_000,
        SlidingWindowTurnThreshold = 12,
        TruncationTokenBudget = 24_000,
    };

    extension(IHostApplicationBuilder builder)
    {
        public void AddAgents()
        {
            var services = builder.Services;

            services.AddA2AGrpc();
            services.AddSingleton<IA2ARequestHandler>(sp =>
                sp.GetRequiredKeyedService<A2AServer>(Agents.RatingAgent)
            );

            builder.AddAIProject().WithLlmModels().WithDecisionModels().WithAITelemetry();
            builder.AddPresidio();

            builder.AddMcpClient(Constants.Aspire.Services.McpTools);

            builder.AddAgentGovernance("Policies/rating-agent.yaml");

            services.AddSingleton<ReviewTool>();

            builder
                .AddAIAgent(Agents.RatingAgent, (sp, key) =>
                {
                    var baseChatClient = sp.GetRequiredService<IChatClient>();
                    var compactionProvider = CompactionPipelineFactory.CreateFull(
                        baseChatClient,
                        _ratingCompactionOptions
                    );

                    var chatClient = baseChatClient
                        .AsBuilder()
                        .UseAgentPipeline(sp, compactionProvider, inner =>
                            inner.Use(
                                RatingOutputGuardrailMiddleware.InvokeAsync,
                                RatingOutputGuardrailMiddleware.InvokeStreamingAsync
                            )
                        )
                        .Build(sp);

                    var reviewPlugin = sp.GetRequiredService<ReviewTool>();

                    return chatClient.CreateGovernedAgent(
                        sp,
                        DefinitionFile,
                        key,
                        new()
                        {
                            McpClient = sp.GetRequiredService<McpClient>(),
                            IncludeDeclaredMcpTools = true,
                            AllowMcpSkills = true,
                            SkillNames = new HashSet<string>(
                                ["review-analysis"],
                                StringComparer.OrdinalIgnoreCase
                            ),
                            AdditionalTools = reviewPlugin.AsAITools(),
                            AllowConcurrentInvocation = true,
                        }
                    );
                })
                .AddA2AServer();
        }
    }
}
