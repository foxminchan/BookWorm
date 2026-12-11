using AgentGovernance.Extensions.ModelContextProtocol;
using BookWorm.Chassis.Security.Extensions;
using BookWorm.Chassis.Utilities.Configurations;
using BookWorm.Constants.Aspire;
using BookWorm.Constants.Core;
using BookWorm.McpTools.Options;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;
using Microsoft.Identity.Web;
using ModelContextProtocol.AspNetCore;
using ModelContextProtocol.Extensions.Skills;
using ModelContextProtocol.Protocol;

namespace BookWorm.McpTools.Extensions;

internal static class Extensions
{
    private const string ActivitySourceName = "Experimental.ModelContextProtocol";

    extension(IHostApplicationBuilder builder)
    {
        public void AddApplicationServices()
        {
            var services = builder.Services;

            builder.AddMcpCors();

            builder.AddDefaultAuthentication();

            services
                .AddAuthorizationBuilder()
                .SetDefaultPolicy(
                    new AuthorizationPolicyBuilder()
                        .RequireAuthenticatedUser()
                        .RequireScope($"{Services.McpTools}_{Authorization.Actions.Read}")
                        .Build()
                );

            services.AddHttpContextAccessor();

            // Add exception handlers
            services.AddGlobalExceptionHandler();
            services.AddProblemDetails();

            builder.AddRateLimiting();

            // Configure gRPC clients
            builder.AddGrpcServices();

            services
                .AddMcpServer()
                .WithGovernance(o =>
                {
                    o.PolicyPaths.Add(
                        Path.Combine(
                            AppContext.BaseDirectory,
                            "AI",
                            "Governance",
                            "Policies",
                            "default.yaml"
                        )
                    );
                    o.PolicyPaths.Add(
                        Path.Combine(AppContext.BaseDirectory, "Policies", "mcp-tools.yaml")
                    );
                    o.RequireAuthenticatedAgentId = false;
                    o.DefaultAgentId = $"did:mesh:bookworm:{ServerInfoOptions.Name}";
                    o.ServerName = ServerInfoOptions.Name;
                })
                .WithHttpTransport(o => o.SessionMode = HttpServerSessionMode.Stateless)
                .AddAuthorizationFilters()
                .WithToolsFromAssembly()
                .WithPromptsFromAssembly()
                .WithResourcesFromAssembly()
                .WithSkillsFromSubdirectories(Path.Combine(AppContext.BaseDirectory, "Skills"));

            builder.Configure<ServerInfoOptions>(ServerInfoOptions.ConfigurationSection);

            services
                .AddOptions<McpServerOptions>()
                .Configure(
                    (
                        McpServerOptions options,
                        IOptionsMonitor<ServerInfoOptions> serverInfoOptions
                    ) =>
                    {
                        var value = serverInfoOptions.CurrentValue;
                        options.ServerInfo = new()
                        {
                            Name = ServerInfoOptions.Name,
                            Version = value.Version,
                            Title = value.Title,
                            WebsiteUrl = value.WebsiteUrl,
                            Icons = value
                                .Icons?.Select(i => new Icon
                                {
                                    Source = i.Src,
                                    MimeType = i.MimeType,
                                    Sizes = i.Sizes?.ToList(),
                                })
                                .ToList(),
                        };

                        options.ServerInstructions = """
                            This is the BookWorm MCP server. It exposes tools and resources for
                            interacting with the BookWorm bookstore platform.

                            Available capabilities:
                            - search_catalog: Search books by description or keyword
                            - get_book: Retrieve full details for a specific book by ID
                            - list_categories: List all book categories
                            - list_authors: List all authors in the catalog

                            Prompts:
                            - recommend_books: Generate a structured recommendation request
                            - summarize_rating: Summarize book review content for rating analysis
                            - reduce_rating_summaries: Merge partial review summaries into one summary
                            - analyze_book_quality: Assess dominant negative review patterns for application classification

                            Skills:
                            - skill://book-catalog/SKILL.md: Search and recommend books from BookWorm's catalog
                            - skill://review-analysis/SKILL.md: Summarize customer reviews and assess book quality signals
                            - skill://store-policies/SKILL.md: Answer questions about BookWorm store policies and services
                            """;
                    }
                );

            services
                .AddOpenTelemetry()
                .WithMetrics(m => m.AddMeter(ActivitySourceName).AddMeter("agent_governance"))
                .WithTracing(t => t.AddSource(ActivitySourceName));
        }
    }
}
