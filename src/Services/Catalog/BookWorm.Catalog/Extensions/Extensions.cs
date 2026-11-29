using BookWorm.Catalog.Configurations;
using BookWorm.Catalog.Features.Books.Create;
using BookWorm.Catalog.Features.Books.Update;
using BookWorm.Chassis.CQRS;
using BookWorm.Chassis.EventBus.Wolverine;
using BookWorm.Chassis.OpenTelemetry;
using BookWorm.Chassis.Security.Extensions;
using BookWorm.Chassis.Utilities.Configurations;
using BookWorm.Chassis.Utilities.Converters;
using BookWorm.Constants.Aspire;
using BookWorm.ServiceDefaults.ApiSpecification.OpenApi.Transformers;
using BookWorm.ServiceDefaults.Cors;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Identity.Web;

namespace BookWorm.Catalog.Extensions;

internal static class Extensions
{
    extension(IHostApplicationBuilder builder)
    {
        public void AddApplicationServices()
        {
            var services = builder.Services;

            builder.AddDefaultCors();

            builder.AddAppSettings<CatalogAppSettings>();

            builder.AddDefaultAuthentication();

            services.AddAuthorizationPolicies();

            // Add exception handlers
            services.AddValidationExceptionHandler();
            services.AddNotFoundExceptionHandler();
            services.AddGlobalExceptionHandler();
            services.AddProblemDetails();

            // Configure Mediator
            services
                .AddMediator(options => options.ServiceLifetime = ServiceLifetime.Scoped)
                .ApplyLoggingBehavior()
                .ApplyActivityBehavior()
                .ApplyValidationBehavior()
                .ApplyTransactionBehavior<CatalogDbContext>()
                .AddScoped<IPipelineBehavior<CreateBookCommand, BookId>, CreateBookPreProcessor>()
                .AddScoped<IPipelineBehavior<UpdateBookCommand, Unit>, UpdateBookPreProcessor>()
                .AddScoped<IPipelineBehavior<UpdateBookCommand, Unit>, UpdateBookPostProcessor>();

            builder.AddRateLimiting();

            services.AddApiVersioning().AddGrpc();
            services.AddGrpc(options =>
            {
                options.EnableDetailedErrors = builder.Environment.IsDevelopment();
                options.Interceptors.Add<GrpcExceptionInterceptor>();
            });

            services.AddGrpcHealthChecks();

            services.ConfigureHttpJsonOptions(options =>
            {
                options.SerializerOptions.Converters.Add(StringTrimmerJsonConverter.Instance);
                options.SerializerOptions.Converters.Add(DecimalJsonConverter.Instance);
            });

            // Add database configuration
            builder.AddPersistenceServices();

            // Configure FluentValidation
            services.AddValidatorsFromAssemblyContaining<CatalogApiMarker>(
                includeInternalTypes: true
            );

            services.AddActivityScope().AddCommandHandlerMetrics().AddQueryHandlerMetrics();

            // Configure AI
            builder.AddAI();

            // Configure endpoints
            services.AddVersioning();
            services.AddEndpoints(typeof(CatalogApiMarker));
            services.AddDefaultOpenApi(options =>
                options
                    .MapVogenTypesInCatalogApiMarker()
                    .ApplyOpenApiInfoDefinitions<CatalogAppSettings>()
            );

            // Configure Mapper
            services.AddMapper(typeof(CatalogApiMarker));

            // Configure EventBus
            builder.AddEventBus<CatalogApiMarker>(opts =>
            {
                opts.UsePostgresOutbox(builder.Configuration, Components.Database.Catalog);

                // Preserve per-book / per-feedback ordering on Kafka so concurrent
                // rating updates for the same book land on a single partition.
                opts.MessagePartitioning.ByPropertyNamed("BookId", "FeedbackId");
            });
        }
    }

    extension(IServiceCollection services)
    {
        internal void AddAuthorizationPolicies()
        {
            services
                .AddAuthorizationBuilder()
                .AddPolicy(Authorization.Policies.AdminRead, policy =>
                {
                    policy
                        .RequireAuthenticatedUser()
                        .RequireRole(Authorization.Roles.Admin)
                        .RequireScope($"{Services.Catalog}_{Authorization.Actions.Read}");
                })
                .AddPolicy(Authorization.Policies.AdminWrite, policy =>
                {
                    policy
                        .RequireAuthenticatedUser()
                        .RequireRole(Authorization.Roles.Admin)
                        .RequireScope($"{Services.Catalog}_{Authorization.Actions.Write}");
                })
                .AddPolicy(Authorization.Policies.BusinessUserRead, policy =>
                {
                    policy
                        .RequireAuthenticatedUser()
                        .RequireRole(Authorization.Roles.BusinessUser, Authorization.Roles.Admin)
                        .RequireScope($"{Services.Catalog}_{Authorization.Actions.Read}");
                })
                .AddPolicy(Authorization.Policies.BusinessUserWrite, policy =>
                {
                    policy
                        .RequireAuthenticatedUser()
                        .RequireRole(Authorization.Roles.BusinessUser, Authorization.Roles.Admin)
                        .RequireScope($"{Services.Catalog}_{Authorization.Actions.Write}");
                })
                .SetDefaultPolicy(
                    new AuthorizationPolicyBuilder()
                        .RequireAuthenticatedUser()
                        .RequireScope($"{Services.Catalog}_{Authorization.Actions.Read}")
                        .Build()
                );
        }
    }
}
