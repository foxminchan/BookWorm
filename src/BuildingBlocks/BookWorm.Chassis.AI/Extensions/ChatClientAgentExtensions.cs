using BookWorm.Chassis.AI.Agents;
using BookWorm.Chassis.AI.Governance;
using BookWorm.Chassis.AI.Middlewares.Guardrail;
using BookWorm.Chassis.AI.Middlewares.PII;
using BookWorm.Chassis.Security.Extensions;
using Microsoft.Agents.AI;
using Microsoft.Agents.AI.Compaction;
using Microsoft.Agents.AI.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Client;

namespace BookWorm.Chassis.AI.Extensions;

public static class ChatClientAgentExtensions
{
    extension(ChatClientBuilder builder)
    {
        /// <summary>
        ///     Applies the standard agent chat-client middleware stack in canonical order:
        ///     approval response binding, approval-not-required bypassing, PII redaction,
        ///     function invocation, input/output guardrails, optional inner middleware,
        ///     context compaction, and OpenTelemetry instrumentation.
        /// </summary>
        /// <param name="services">The DI service provider used to resolve middleware dependencies.</param>
        /// <param name="compactionProvider">The compaction provider applied inside the function-invocation loop.</param>
        /// <param name="configureInner">
        ///     Optional hook to insert agent-specific middleware between the shared guardrail middleware
        ///     and the compaction provider.
        /// </param>
        /// <param name="allowConcurrentInvocation">
        ///     Whether multiple tool calls requested in a single turn may execute concurrently. Defaults to
        ///     <see langword="false" />.
        /// </param>
        /// <param name="configureBeforeFunctionInvocation">
        ///     Optional hook to insert middleware after PII redaction and before function invocation.
        /// </param>
        /// <returns>The configured <see cref="ChatClientBuilder" /> for fluent chaining.</returns>
        /// <exception cref="ArgumentNullException">
        ///     <paramref name="services" /> or <paramref name="compactionProvider" /> is <see langword="null" />.
        /// </exception>
        /// <remarks>
        ///     When passing the resulting <see cref="IChatClient" /> to <see cref="CreateGovernedAgent" />,
        ///     set <see cref="GovernedAgentOptions.UseProvidedChatClientAsIs" /> to <see langword="true" />
        ///     so default <see cref="ChatClientAgent" /> wrappers are not layered twice.
        /// </remarks>
        public ChatClientBuilder UseAgentPipeline(
            IServiceProvider services,
            CompactionProvider compactionProvider,
            Action<ChatClientBuilder>? configureInner = null,
            bool allowConcurrentInvocation = false,
            Action<ChatClientBuilder>? configureBeforeFunctionInvocation = null
        )
        {
            ArgumentNullException.ThrowIfNull(builder);
            ArgumentNullException.ThrowIfNull(services);
            ArgumentNullException.ThrowIfNull(compactionProvider);

            builder
                .UseApprovalResponseBinding()
                .UseApprovalNotRequiredFunctionBypassing()
                .UsePIIMiddleware(services);

            configureBeforeFunctionInvocation?.Invoke(builder);

            builder
                .UseFunctionInvocation(services.GetService<ILoggerFactory>(), func =>
                    func.AllowConcurrentInvocation = allowConcurrentInvocation
                )
                .UseGuardrailMiddleware();

            configureInner?.Invoke(builder);

            return builder.UseAIContextProviders(compactionProvider).UseOpenTelemetry();
        }
    }

    extension(IChatClient chatClient)
    {
        /// <summary>
        ///     Initializes a governed <see cref="AIAgent" /> from a YAML definition with optional MCP tools,
        ///     filtered MCP skills, additional tools, and context providers.
        /// </summary>
        /// <param name="services">The service provider used to resolve governance and logging services.</param>
        /// <param name="definitionFile">The definition path relative to the application output directory.</param>
        /// <param name="agentName">The expected agent name in the definition.</param>
        /// <param name="agentOptions">Optional configuration for tools, skills, context providers, and concurrency.</param>
        /// <returns>The initialized, OpenTelemetry-instrumented, governance-wrapped <see cref="AIAgent" />.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="services" /> is <see langword="null" />.</exception>
        /// <exception cref="ArgumentException">
        ///     <paramref name="definitionFile" /> or <paramref name="agentName" /> is <see langword="null" />, empty, or
        ///     whitespace.
        /// </exception>
        /// <exception cref="InvalidOperationException">
        ///     Required MCP configuration is missing, MCP skill trust opt-in is not enabled, or
        ///     <see cref="GovernedAgentOptions.ConfigureAgent" /> returns <see langword="null" />.
        /// </exception>
        /// <remarks>
        ///     Wraps the constructed <see cref="ChatClientAgent" /> with <c>UseOpenTelemetry()</c> before applying
        ///     <see cref="GovernedAgentOptions.ConfigureAgent" /> and governance middleware.
        /// </remarks>
        public AIAgent CreateGovernedAgent(
            IServiceProvider services,
            string definitionFile,
            string agentName,
            GovernedAgentOptions? agentOptions = null
        )
        {
            ArgumentNullException.ThrowIfNull(chatClient);
            ArgumentNullException.ThrowIfNull(services);
            ArgumentException.ThrowIfNullOrWhiteSpace(definitionFile);
            ArgumentException.ThrowIfNullOrWhiteSpace(agentName);

            var (options, toolNames) = AgentDefinitionLoader.Load(definitionFile, agentName);

            if (agentOptions is not null)
            {
                options
                    .ConfigureTools(agentOptions, toolNames, agentName)
                    .ConfigureContextProviders(agentOptions, services, agentName);
            }

            var agentBuilder = new ChatClientAgent(chatClient, options)
                .AsBuilder()
                .UseOpenTelemetry();

            if (
                agentOptions?.ToolApprovalOptions is not null
                || agentOptions?.ApprovalRequiredToolNames is { Count: > 0 }
            )
            {
                agentBuilder.UseToolApproval(agentOptions.ToolApprovalOptions);
            }

            var agent = agentBuilder.Build(services);

            if (agentOptions?.ConfigureAgent is { } configureAgent)
            {
                agent = configureAgent(agent)
                    ?? throw new InvalidOperationException(
                        $"ConfigureAgent returned null for agent '{agentName}'."
                    );
            }

            return agent.WithAgentGovernance(services, agentName);
        }

        /// <summary>
        ///     Initializes a governed subagent from a YAML definition and its declared MCP tools.
        /// </summary>
        /// <param name="services">The service provider used to resolve governance services.</param>
        /// <param name="mcpClient">The MCP client that provides the tools declared by the definition.</param>
        /// <param name="definitionFile">The definition path relative to the application output directory.</param>
        /// <param name="agentName">The expected agent name in the definition.</param>
        /// <param name="useProvidedChatClientAsIs">
        ///     Whether to skip <see cref="ChatClientAgent" />'s default middleware wrappers when the caller already
        ///     configured the full pipeline via <see cref="UseAgentPipeline" />.
        /// </param>
        /// <returns>The initialized subagent.</returns>
        public AIAgent InitSubAgent(
            IServiceProvider services,
            McpClient mcpClient,
            string definitionFile,
            string agentName,
            bool useProvidedChatClientAsIs = false
        )
        {
            ArgumentNullException.ThrowIfNull(mcpClient);

            return chatClient.CreateGovernedAgent(
                services,
                definitionFile,
                agentName,
                new()
                {
                    McpClient = mcpClient,
                    IncludeDeclaredMcpTools = true,
                    AllowConcurrentInvocation = true,
                    UseProvidedChatClientAsIs = useProvidedChatClientAsIs,
                }
            );
        }
    }

    extension(ChatClientAgentOptions options)
    {
        private ChatClientAgentOptions ConfigureTools(
            GovernedAgentOptions agentOptions,
            IReadOnlySet<string> toolNames,
            string agentName
        )
        {
            List<AITool> tools = [];

            if (agentOptions.IncludeDeclaredMcpTools)
            {
                var mcpClient = agentOptions.McpClient
                    ?? throw new InvalidOperationException(
                        $"McpClient is required when IncludeDeclaredMcpTools is enabled for agent '{agentName}'."
                    );

                tools.AddRange(mcpClient.GetAgentTools(toolNames));
            }

            if (agentOptions.AdditionalTools is { } additionalTools)
            {
                tools.AddRange(additionalTools);
            }

            if (tools.Count > 0)
            {
                ChatClientAgentOptions.ApplyToolApprovals(
                    tools,
                    agentOptions.ApprovalRequiredToolNames
                );
                (options.ChatOptions ??= new()).Tools = tools;
            }
            else if (!agentOptions.IncludeDeclaredMcpTools && options.ChatOptions is not null)
            {
                options.ChatOptions.Tools = [];
            }

            options.AllowConcurrentInvocation = agentOptions.AllowConcurrentInvocation;
            options.PersistPartialMessagesOnCancellation =
                agentOptions.PersistPartialMessagesOnCancellation;
            options.UseProvidedChatClientAsIs = agentOptions.UseProvidedChatClientAsIs;

            return options;
        }

        private static void ApplyToolApprovals(
            List<AITool> tools,
            IReadOnlySet<string>? approvalRequiredToolNames
        )
        {
            if (approvalRequiredToolNames is not { Count: > 0 })
            {
                return;
            }

            for (var i = 0; i < tools.Count; i++)
            {
                if (
                    tools[i] is AIFunction function and not ApprovalRequiredAIFunction
                    && approvalRequiredToolNames.Contains(function.Name)
                )
                {
                    tools[i] = new ApprovalRequiredAIFunction(function);
                }
            }
        }

        private void ConfigureContextProviders(
            GovernedAgentOptions agentOptions,
            IServiceProvider services,
            string agentName
        )
        {
            List<AIContextProvider> contextProviders = [];

            if (agentOptions.SkillNames is { Count: > 0 } skillNames)
            {
                if (!agentOptions.AllowMcpSkills)
                {
                    throw new InvalidOperationException(
                        "Loading MCP SkillNames into AIContextProviders requires explicit MCP trust opt-in "
                            + $"(AllowMcpSkills=true) for agent '{agentName}'."
                    );
                }

                var mcpClient = agentOptions.McpClient
                    ?? throw new InvalidOperationException(
                        $"McpClient is required when SkillNames are configured for agent '{agentName}'."
                    );

                var skillsOptions = agentOptions.McpSkillsOptions
                    ?? new()
                    {
                        CacheIsolationKeySelector = CreateDefaultCacheIsolationKeySelector(
                            services
                        ),
                    };

                contextProviders.Add(
                    mcpClient.CreateSkillsProvider(
                        skillNames,
                        services.GetService<ILoggerFactory>(),
                        skillsOptions
                    )
                );
            }

            if (agentOptions.AdditionalContextProviders is { } additionalContextProviders)
            {
                contextProviders.AddRange(additionalContextProviders);
            }

            if (contextProviders.Count > 0)
            {
                options.AIContextProviders = contextProviders;
            }
        }
    }

    private static Func<
        AgentSkillsSourceContext,
        CancellationToken,
        ValueTask<string>
    > CreateDefaultCacheIsolationKeySelector(IServiceProvider services)
    {
        var isolationKeyProvider = services.GetService<IsolationKeyProvider>();
        var httpContextAccessor = services.GetService<IHttpContextAccessor>();

        return async (_, cancellationToken) =>
        {
            if (isolationKeyProvider is not null)
            {
                var isolationKey = await isolationKeyProvider.GetIsolationKeyAsync(
                    cancellationToken
                );

                if (!string.IsNullOrWhiteSpace(isolationKey))
                {
                    return isolationKey;
                }
            }

            var user = httpContextAccessor?.HttpContext?.User;
            var callerId = user?.Identity?.IsAuthenticated == true ? user.GetUserId() : null;

            return string.IsNullOrWhiteSpace(callerId) ? "anonymous" : callerId;
        };
    }
}
