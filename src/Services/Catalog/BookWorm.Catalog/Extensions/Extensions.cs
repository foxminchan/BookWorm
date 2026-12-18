using BookWorm.Catalog.Configurations;
using BookWorm.Catalog.Features.Books.Create;
using BookWorm.Catalog.Features.Books.Update;
using BookWorm.Chassis.CQRS;
using BookWorm.Chassis.Data.CQRS;
using BookWorm.Chassis.Data.Exceptions;
using BookWorm.Chassis.Data.Mapper;
using BookWorm.Chassis.Endpoints.OpenApi.Transformers;
using BookWorm.Chassis.EventBus.Wolverine;
using BookWorm.Chassis.Http.Exceptions;
using BookWorm.Chassis.OpenTelemetry;
using BookWorm.Chassis.Security.Extensions;
using BookWorm.Chassis.Utilities.Configurations;
using BookWorm.Chassis.Utilities.Converters;
using BookWorm.Constants.Aspire;
using BookWorm.ServiceDefaults.Cors;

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

            services
                .AddAuthorizationBuilder()
                .AddScopePolicy(
                    Authorization.Policies.Admin,
                    Services.Catalog,
                    Authorization.Actions.Write,
                    Authorization.Roles.Admin
                )
                .AddScopePolicy(
                    Authorization.Policies.BusinessUser,
                    Services.Catalog,
                    Authorization.Actions.Write,
                    Authorization.Roles.BusinessUser,
                    Authorization.Roles.Admin
                )
                .SetDefaultScopePolicy(Services.Catalog, Authorization.Actions.Read);

            // Add exception handlers
            services.AddDefaultExceptionHandlers(s => s.AddConcurrencyExceptionHandler());

            // Configure Mediator
            services
                .AddMediator(options => options.ServiceLifetime = ServiceLifetime.Scoped)
                .ApplyDefaultBehaviors()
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
                opts.MessagePartitioning.ByPropertyNamed(nameof(BookId), "FeedbackId");
            });
        }
    }
}
