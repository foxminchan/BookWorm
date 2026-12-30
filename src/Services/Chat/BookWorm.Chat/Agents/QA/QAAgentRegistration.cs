using BookWorm.Chassis.AI.Middlewares.DecisionToolSelection;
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
                var chatClient = sp.GetRequiredService<IChatClient>()
                    .AsBuilder()
                    .UseAgentPipeline(
                        sp,
                        CompactionPipelineFactory.CreateLight(),
                        configureBeforeFunctionInvocation: b =>
                            b.UseDecisionToolSelection(
                                sp,
                                HarnessProviderFactory.CreateQAAgentToolSelectionOptions()
                            )
                    )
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
                        AdditionalContextProviders = [new AGUIClientContextProvider(false)],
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
