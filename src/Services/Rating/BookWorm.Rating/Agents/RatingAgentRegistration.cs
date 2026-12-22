using A2A;
using BookWorm.Chassis.AI.Compaction;
using BookWorm.Chassis.AI.Extensions;
using BookWorm.Chassis.AI.Governance;
using BookWorm.Rating.Tools;
using Microsoft.Agents.AI.Hosting;
using ModelContextProtocol.Client;

namespace BookWorm.Rating.Agents;

public static class RatingAgentRegistration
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
        /// <summary>
        ///     Registers the Rating AI agent, its governance policies, compaction pipeline, review tools, and A2A server.
        /// </summary>
        public void AddRatingAgent()
        {
            var services = builder.Services;

            services.AddA2AGrpc();
            services.AddSingleton<IA2ARequestHandler>(sp =>
                sp.GetRequiredKeyedService<A2AServer>(Constants.Other.Agents.RatingAgent)
            );

            services.AddSingleton<ReviewTool>();

            builder
                .AddAgentGovernance("Policies/rating-agent.yaml")
                .AddAIAgent(Constants.Other.Agents.RatingAgent, (sp, key) =>
                {
                    var baseChatClient = sp.GetRequiredService<IChatClient>();
                    var compactionProvider = CompactionPipelineFactory.CreateFull(
                        baseChatClient,
                        _ratingCompactionOptions
                    );

                    var chatClient = baseChatClient
                        .AsBuilder()
                        .UseAgentPipeline(sp, compactionProvider, allowConcurrentInvocation: true)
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
                            UseProvidedChatClientAsIs = true,
                        }
                    );
                })
                .AddA2AServer();
        }
    }
}
