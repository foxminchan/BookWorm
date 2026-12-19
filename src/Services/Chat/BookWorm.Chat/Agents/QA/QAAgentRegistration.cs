using BookWorm.Chat.Orchestration;

namespace BookWorm.Chat.Agents.QA;

internal static class QAAgentRegistration
{
    private const string DefinitionFile = "Agents/QA/qa-agent.yaml";

    extension(IHostApplicationBuilder builder)
    {
        public void AddQAAgent()
        {
            builder.AddAIAgent(Constants.Other.Agents.QAAgent, (sp, key) =>
            {
                var baseChatClient = sp.GetRequiredService<IChatClient>();
                var fastChatClient = sp.ResolveFastChatClient();
                var chatClient = DecisionModelRoutingMiddlewareExtensions
                    .CreateDecisionRoutingChatClient(sp, fastChatClient, baseChatClient)
                    .AsBuilder()
                    .UseDecisionToolSelection(
                        sp,
                        HarnessProviderFactory.CreateQAAgentToolSelectionOptions()
                    )
                    .UseAgentPipeline(sp, CompactionPipelineFactory.CreateLight())
                    .Build(sp);

                return chatClient.CreateGovernedAgent(
                    sp,
                    DefinitionFile,
                    key,
                    new()
                    {
                        McpClient = sp.GetRequiredService<McpClient>(),
                        AllowMcpSkills = true,
                        PersistPartialMessagesOnCancellation = true,
                        UseProvidedChatClientAsIs = true,
                        AdditionalContextProviders = [new AGUIClientContextProvider()],
                        SkillNames = new HashSet<string>(
                            ["store-policies"],
                            StringComparer.OrdinalIgnoreCase
                        ),
                    }
                );
            });
        }
    }
}
