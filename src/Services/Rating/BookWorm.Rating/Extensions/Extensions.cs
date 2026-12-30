using BookWorm.Chassis.Caching;
using BookWorm.Chassis.CQRS;
using BookWorm.Chassis.Data.EF;
using BookWorm.Chassis.Data.Exceptions;
using BookWorm.Chassis.Data.Repository;
using BookWorm.Chassis.Endpoints.OpenApi.Transformers;
using BookWorm.Chassis.EventBus.Wolverine;
using BookWorm.Chassis.Security.Extensions;
using BookWorm.Chassis.Utilities.Configurations;
using BookWorm.Rating.Configurations;
using BookWorm.Rating.Infrastructure.AI;
using BookWorm.Rating.Infrastructure.Moderation;
using BookWorm.Rating.Infrastructure.Summarizer;
using BookWorm.ServiceDefaults.Cors;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Wolverine.CosmosDb;

namespace BookWorm.Rating.Extensions;

internal static class Extensions
{
    extension(IHostApplicationBuilder builder)
    {
        public void AddApplicationServices()
        {
            var services = builder.Services;

            builder.AddDefaultCors();

            builder.AddAppSettings<RatingAppSettings>();

            builder.AddDefaultAuthentication();

            services
                .AddAuthorizationBuilder()
                .AddScopePolicy(
                    Authorization.Policies.Admin,
                    Services.Rating,
                    Authorization.Actions.Write,
                    Authorization.Roles.Admin
                )
                .AddScopePolicy(
                    Authorization.Policies.Read,
                    Services.Rating,
                    Authorization.Actions.Read
                )
                .AddScopePolicy(
                    Authorization.Policies.Write,
                    Services.Rating,
                    Authorization.Actions.Write
                )
                .SetDefaultScopePolicy(Services.Rating, Authorization.Actions.Read);

            // Add exception handlers
            services.AddDefaultExceptionHandlers(s => s.AddConcurrencyExceptionHandler());

            // Configure Mediator
            services
                .AddMediator(options =>
                {
                    options.ServiceLifetime = ServiceLifetime.Scoped;
                    options.Assemblies = [typeof(RatingApiMarker)];
                    options.GenerateTypesAsInternal = true;
                })
                .ApplyDefaultBehaviors();

            builder.AddRateLimiting();

            // Add database configuration
            var cosmosCs = builder.Configuration.GetConnectionString(Components.Container.Feedbacks)
                ?? builder.Configuration.GetConnectionString(Components.Database.Rating);
            var hasCosmos = !string.IsNullOrWhiteSpace(cosmosCs);
            services.AddAuditableEntityInterceptor();
            services.AddEventDispatchInterceptor();
            services.AddDbContext<RatingDbContext>(
                (sp, options) =>
                {
                    if (hasCosmos)
                    {
                        options.UseCosmos(cosmosCs!, Components.Database.Rating);
                    }

                    options.UseQueryTrackingBehavior(QueryTrackingBehavior.NoTracking);

                    var interceptors = sp.GetServices<IInterceptor>().ToArray();

                    if (interceptors.Length != 0)
                    {
                        options.AddInterceptors(interceptors);
                    }
                }
            );
            builder.EnrichCosmosDbContext<RatingDbContext>();
            services.AddRepositories(typeof(RatingApiMarker));

            if (hasCosmos)
            {
                services.AddSingleton(sp =>
                {
                    using var scope = sp.CreateScope();
                    return scope
                        .ServiceProvider.GetRequiredService<RatingDbContext>()
                        .Database.GetCosmosClient();
                });
            }

            // Configure Redis Cache
            builder
                .AddRedisClientBuilder(Components.Redis, o => o.DisableAutoActivation = false)
                .WithAzureAuthentication();

            builder.AddCaching();

            // Configure FluentValidation
            services.AddValidatorsFromAssemblyContaining<RatingApiMarker>(
                includeInternalTypes: true
            );

            // Configure EventBus first
            builder.AddEventBus<RatingApiMarker>(opts =>
            {
                if (hasCosmos)
                {
                    opts.UseCosmosDbPersistence(Components.Database.Rating);
                    opts.EnableDurableMessaging();
                    // Cosmos DB has no cross-partition transaction, so eager idempotency
                    // relies on a lease-based claim + container TTL; keep comfortably
                    // above the slowest handler runtime.
                    opts.Durability.IdempotencyLease = TimeSpan.FromMinutes(5);
                }

                opts.Policies.OnTransientCosmosDbFailure().ApplyDefaultTransientRetry();

                // Preserve per-book / per-feedback ordering on Kafka so concurrent
                // rating updates for the same book land on a single partition.
                opts.MessagePartitioning.ByPropertyNamed("BookId", "FeedbackId");
            });

            // Then register event-related services
            services.AddEventDispatcher();
            services.AddScoped<IEventMapper, EventMapper>();

            // Configure endpoints
            services.AddEndpoints(typeof(RatingApiMarker));
            services
                .AddVersioning()
                .AddDefaultOpenApi(options =>
                    options
                        .MapVogenTypesInRatingApiMarker()
                        .ApplyOpenApiInfoDefinitions<RatingAppSettings>()
                );

            builder.AddAIInfrastructure();
            builder.AddReviewModeration();
            builder.AddSummarizer();

            // Configure ClaimsPrincipal
            services.AddClaimsPrincipal();
        }
    }
}
