using Azure.AI.Projects;
using BookWorm.Chat.Orchestration;
using Microsoft.Agents.AI.Foundry;

namespace BookWorm.Chat.Agents.Book;

internal static class BookAgentRegistration
{
    private const string DefinitionFile = "Agents/Book/book-agent.yaml";

    private const string CatalogResearcherDefinitionFile = "Agents/Book/catalog-researcher.yaml";

    private const string RecommendationResearcherDefinitionFile =
        "Agents/Book/recommendation-researcher.yaml";

    private const string FileMemoryRootConfigKey = "Chat:Harness:FileMemory:Root";

    extension(IHostApplicationBuilder builder)
    {
        public void AddBookAgent()
        {
            builder.Services.AddSingleton(sp =>
                HarnessProviderFactory.CreateFoundryMemoryProvider(
                    sp.GetRequiredService<AIProjectClient>(),
                    sp.GetRequiredService<IConfiguration>(),
                    sp.GetRequiredService<IHttpContextAccessor>(),
                    sp.GetService<ILoggerFactory>()
                )
            );

            builder.AddAIAgent(Constants.Other.Agents.BookAgent, (sp, key) =>
            {
                var baseChatClient = sp.GetRequiredService<IChatClient>();
                var chatClient = baseChatClient
                    .AsBuilder()
                    .UseAGUIClientContext()
                    .UseDecisionToolSelection(
                        sp,
                        HarnessProviderFactory.CreateBookAgentToolSelectionOptions()
                    )
                    .UseAgentPipeline(sp, CompactionPipelineFactory.CreateFull(baseChatClient))
                    .Build(sp);

                var configuration = sp.GetRequiredService<IConfiguration>();
                var mcpClient = sp.GetRequiredService<McpClient>();
                var fileMemoryRoot = configuration.GetValue(
                    FileMemoryRootConfigKey,
                    Path.Combine(AppContext.BaseDirectory, "agent-files")
                );

                var (todoProvider, modeProvider) = HarnessProviderFactory.CreatePlanningProviders();
                var fileMemoryProvider = HarnessProviderFactory.CreateFileMemoryProvider(
                    fileMemoryRoot
                );

                List<AIContextProvider> contextProviders =
                [
                    todoProvider,
                    modeProvider,
                    fileMemoryProvider,
                ];

                if (sp.GetService<FoundryMemoryProvider>() is { } foundryMemoryProvider)
                {
                    contextProviders.Add(foundryMemoryProvider);
                }

                var catalogResearcher = chatClient.InitSubAgent(
                    sp,
                    mcpClient,
                    CatalogResearcherDefinitionFile,
                    "book-catalog-researcher"
                );

                var recommendationResearcher = chatClient.InitSubAgent(
                    sp,
                    mcpClient,
                    RecommendationResearcherDefinitionFile,
                    "book-recommendation-researcher"
                );

                return chatClient.CreateGovernedAgent(
                    sp,
                    DefinitionFile,
                    key,
                    new()
                    {
                        McpClient = mcpClient,
                        IncludeDeclaredMcpTools = true,
                        AllowMcpSkills = true,
                        SkillNames = new HashSet<string>(
                            ["book-catalog"],
                            StringComparer.OrdinalIgnoreCase
                        ),
                        AdditionalTools = SubAgentFactory.Create(
                            catalogResearcher,
                            recommendationResearcher
                        ),
                        AdditionalContextProviders = contextProviders,
                        AllowConcurrentInvocation = true,
                        PersistPartialMessagesOnCancellation = true,
                        ConfigureAgent = agent =>
                            HarnessProviderFactory.WrapWithTodoLoop(
                                agent,
                                configuration,
                                sp.GetService<ILoggerFactory>()
                            ),
                    }
                );
            });
        }
    }
}
