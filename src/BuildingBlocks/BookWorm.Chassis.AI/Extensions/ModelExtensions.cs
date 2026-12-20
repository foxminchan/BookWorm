using Azure.AI.Extensions.OpenAI;
using Azure.AI.Projects;
using BookWorm.Constants.Aspire;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace BookWorm.Chassis.AI.Extensions;

public static class ModelExtensions
{
    extension(IHostApplicationBuilder builder)
    {
        /// <summary>
        ///     Registers AI services (chat client and embedding generator) based on available
        ///     connection strings in the application configuration.
        /// </summary>
        /// <remarks>
        ///     Conditionally adds an Azure AI Project OpenAI client with chat and embedding support
        ///     if the <c>Components.Foundry.Project</c> connection string is present.
        /// </remarks>
        /// <returns>The <see cref="IHostApplicationBuilder" /> instance for chaining.</returns>
        /// <example>
        ///     <code>
        ///         builder.AddAIServices();
        ///     </code>
        /// </example>
        public IHostApplicationBuilder AddAIProject()
        {
            builder.AddAzureAIProjectClient(Components.Foundry.Project);

            return builder;
        }

        /// <summary>
        ///     Configures AI models for the application, including chat and embedding services.
        /// </summary>
        /// <remarks>
        ///     Adds an Azure AI Project OpenAI client with chat and embedding support.
        ///     Configures the chat client to use function invocation and model logging.
        /// </remarks>
        /// <returns>The <see cref="IHostApplicationBuilder" /> instance for chaining.</returns>
        /// <example>
        ///     <code>
        ///         builder.WithLlmModels();
        ///     </code>
        /// </example>
        public IHostApplicationBuilder WithLlmModels()
        {
            var clientBuilder = builder.AddAzureProjectOpenAIClient(Components.Foundry.Project);

            clientBuilder.AddChatClient(Components.Foundry.Chat);

            var fastChatDeployment = builder.Configuration[
                $"ConnectionStrings:{Components.Foundry.FastChat}"
            ];
            if (!string.IsNullOrWhiteSpace(fastChatDeployment))
            {
                clientBuilder.AddKeyedChatClient(Components.Foundry.FastChat, fastChatDeployment);
            }

            clientBuilder.AddEmbeddingGenerator(Components.Foundry.Embedding);

            return builder;
        }

        /// <summary>
        ///     Configures the <see cref="IDecisionClient" /> backed by Microsoft Foundry's
        ///     <c>Microsoft-Decision-1</c> (<c>/openai/v1/decisions</c>) endpoint.
        /// </summary>
        /// <returns>The <see cref="IHostApplicationBuilder" /> instance for chaining.</returns>
        /// <example>
        ///     <code>
        ///         builder.WithDecisionModels();
        ///     </code>
        /// </example>
        public IHostApplicationBuilder WithDecisionModels()
        {
            builder.Services.AddSingleton(sp =>
                (
                    sp.GetService<ProjectOpenAIClient>()
                    ?? sp.GetRequiredService<AIProjectClient>().ProjectOpenAIClient
                )
                    .GetProjectDecisionsClient()
                    .AsIDecisionClient(Components.Foundry.Decision)
            );

            return builder;
        }

        /// <summary>
        ///     Configures OpenTelemetry tracing and metrics for AI-related components,
        ///     including Microsoft Extensions AI and Microsoft Agents AI sources.
        /// </summary>
        /// <remarks>
        ///     Enables the OpenAI experimental OpenTelemetry switch in development environments.
        ///     Registers tracing sources for agent workflows, runtime, and in-process actors,
        ///     as well as meters for agent governance and AI metrics.
        /// </remarks>
        /// <example>
        ///     <code>
        ///         builder.WithAITelemetry();
        ///     </code>
        /// </example>
        public void WithAITelemetry()
        {
            var services = builder.Services;

            AppContext.SetSwitch(
                "OpenAI.Experimental.EnableOpenTelemetry",
                builder.Environment.IsDevelopment()
            );

            services
                .AddOpenTelemetry()
                .WithTracing(x =>
                    x.AddSource("*Microsoft.Extensions.AI")
                        .AddSource("*Microsoft.Agents.AI")
                        .AddSource("Microsoft.Agents.AI.Workflows*")
                )
                .WithMetrics(x =>
                    x.AddMeter("*Microsoft.Extensions.AI")
                        .AddMeter("*Microsoft.Agents.AI")
                        .AddMeter("agent_governance")
                );
        }
    }

    extension(IServiceProvider services)
    {
        /// <summary>
        ///     Resolves the optional fast/low-cost <see cref="IChatClient" /> registered under
        ///     <see cref="Components.Foundry.FastChat" />, falling back to the primary <see cref="IChatClient" />.
        /// </summary>
        /// <returns>The keyed fast chat client when registered; otherwise the primary chat client.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="services" /> is <see langword="null" />.</exception>
        /// <remarks>
        ///     Use the returned client for background compaction summarization and as the fast tier in
        ///     <see
        ///         cref="Middlewares.DecisionModelRoutingMiddlewareExtensions.CreateDecisionRoutingChatClient(IServiceProvider, IChatClient, IChatClient, Middlewares.ModelRoutingOptions?)" />
        ///     .
        /// </remarks>
        public IChatClient ResolveFastChatClient()
        {
            ArgumentNullException.ThrowIfNull(services);

            return services.GetKeyedService<IChatClient>(Components.Foundry.FastChat)
                ?? services.GetRequiredService<IChatClient>();
        }
    }
}
