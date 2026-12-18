using BookWorm.Chassis.Security.Extensions;
using BookWorm.Chat.Agents.Book;
using BookWorm.Chat.Agents.QA;
using BookWorm.Chat.Agents.Rating;
using BookWorm.Chat.Orchestration;
using BookWorm.ServiceDefaults.Cors;

namespace BookWorm.Chat.Extensions;

internal static class Extensions
{
    extension(IHostApplicationBuilder builder)
    {
        public void AddApplicationServices()
        {
            var services = builder.Services;

            builder.AddDefaultCors();

            builder.AddDefaultAuthentication();

            services
                .AddAuthorizationBuilder()
                .AddScopePolicy(
                    Authorization.Policies.Admin,
                    Services.Chatting,
                    Authorization.Actions.Write,
                    Authorization.Roles.Admin
                )
                .AddScopePolicy(
                    Authorization.Policies.Customer,
                    Services.Chatting,
                    Authorization.Actions.Write,
                    Authorization.Roles.Customer
                )
                .AddScopePolicy(
                    Authorization.Policies.Read,
                    Services.Chatting,
                    Authorization.Actions.Read
                )
                .SetDefaultScopePolicy(
                    Services.Chatting,
                    Authorization.Actions.Write,
                    Authorization.Roles.Customer
                );

            // Configure Blob Storage client for chat session storage
            builder.AddAzureBlobContainerClient(
                Components.Azure.Storage.BlobContainer(Services.Chatting)
            );
            services.UseClaimsBasedAgentIsolation();

            // Add exception handlers
            services.AddNotFoundExceptionHandler();
            services.AddGlobalExceptionHandler();
            services.AddProblemDetails();

            builder.AddRateLimiting();

            services.AddVersioning();
            services.AddEndpoints(typeof(IChatApiMarker));

            // Configure ClaimsPrincipal
            services.AddClaimsPrincipal();

            // AI infrastructure (chat client, telemetry, protocols)
            builder.AddAIInfrastructure();

            // Agent governance (policy enforcement, identity, rings, injection detection)
            builder.AddAgentGovernance("Policies/chat-agents.yaml");

            // Register each agent as a self-contained vertical slice
            builder.AddBookAgent();
            builder.AddQAAgent();
            builder.AddRatingAgent();

            // Compose the multi-agent workflow
            builder.AddChatWorkflow();
        }
    }
}
