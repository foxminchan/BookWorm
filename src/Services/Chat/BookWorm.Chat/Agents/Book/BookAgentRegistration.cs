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

    extension(IHostApplicationBuilder builder)
    {
        public void AddBookAgent()
        {
            builder.Services.AddSingleton(sp =>
                HarnessProviderFactory.CreateFoundryMemoryProvider(
                    sp.GetRequiredService<AIProjectClient>(),
                    sp.GetRequiredService<ChatHarnessOptions>(),
                    sp.GetRequiredService<IHttpContextAccessor>(),
                    sp.GetService<ILoggerFactory>()
                )
            );

            builder.AddAIAgent(Constants.Other.Agents.BookAgent, (sp, key) =>
            {
                var baseChatClient = sp.GetRequiredService<IChatClient>();
                var fastChatClient = sp.ResolveFastChatClient();
                var routedChatClient =
                    DecisionModelRoutingMiddlewareExtensions.CreateDecisionRoutingChatClient(
                        sp,
                        fastChatClient,
                        baseChatClient
                    );
                var toolSelectionOptions =
                    HarnessProviderFactory.CreateBookAgentToolSelectionOptions();

                IChatClient BuildAgentChatClient()
                {
                    return routedChatClient
                        .AsBuilder()
                        .UseDecisionToolSelection(sp, toolSelectionOptions)
                        .UseAgentPipeline(
                            sp,
                            CompactionPipelineFactory.CreateFull(fastChatClient),
                            allowConcurrentInvocation: true
                        )
                        .Build(sp);
                }

                var harnessOptions = sp.GetRequiredService<ChatHarnessOptions>();
                var mcpClient = sp.GetRequiredService<McpClient>();

                var (todoProvider, modeProvider) = HarnessProviderFactory.CreatePlanningProviders();
                var fileMemoryProvider = HarnessProviderFactory.CreateFileMemoryProvider(
                    harnessOptions.FileMemory.Root
                );

                List<AIContextProvider> contextProviders =
                [
                    new AGUIClientContextProvider(),
                    todoProvider,
                    modeProvider,
                    fileMemoryProvider,
                ];

                if (sp.GetService<FoundryMemoryProvider>() is { } foundryMemoryProvider)
                {
                    contextProviders.Add(foundryMemoryProvider);
                }

                var catalogResearcher = BuildAgentChatClient()
                    .InitSubAgent(
                        sp,
                        mcpClient,
                        CatalogResearcherDefinitionFile,
                        "book-catalog-researcher",
                        true
                    );

                var recommendationResearcher = BuildAgentChatClient()
                    .InitSubAgent(
                        sp,
                        mcpClient,
                        RecommendationResearcherDefinitionFile,
                        "book-recommendation-researcher",
                        true
                    );

                return BuildAgentChatClient()
                    .CreateGovernedAgent(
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
                            AdditionalTools =
                            [
                                catalogResearcher.AsAIFunction(
                                    new() { Name = "delegate_book_catalog_researcher" }
                                ),
                                recommendationResearcher.AsAIFunction(
                                    new() { Name = "delegate_book_recommendation_researcher" }
                                ),
                            ],
                            AdditionalContextProviders = contextProviders,
                            AllowConcurrentInvocation = true,
                            PersistPartialMessagesOnCancellation = true,
                            UseProvidedChatClientAsIs = true,
                            ConfigureAgent = agent =>
                                HarnessProviderFactory.WrapWithTodoLoop(
                                    agent,
                                    harnessOptions,
                                    sp.GetService<ILoggerFactory>()
                                ),
                        }
                    );
            });
        }
    }
}
