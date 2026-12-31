using BookWorm.Basket.Configurations;
using BookWorm.Basket.Features.Baskets;
using BookWorm.Basket.Features.Baskets.Get;
using BookWorm.Basket.Features.Wishlist;
using BookWorm.Basket.Features.Wishlist.Get;
using BookWorm.Chassis.Caching;
using BookWorm.Chassis.CQRS;
using BookWorm.Chassis.Endpoints.OpenApi.Transformers;
using BookWorm.Chassis.EventBus.Idempotency;
using BookWorm.Chassis.EventBus.Wolverine;
using BookWorm.Chassis.Logging;
using BookWorm.Chassis.Utilities.Configurations;
using BookWorm.ServiceDefaults.Cors;
using StackExchange.Redis;
using Wolverine.ErrorHandling;

namespace BookWorm.Basket.Extensions;

internal static class Extensions
{
    extension(IHostApplicationBuilder builder)
    {
        public void AddApplicationServices()
        {
            var services = builder.Services;

            builder.AddDefaultCors();

            builder.AddAppSettings<BasketAppSettings>();

            builder.AddDefaultAuthentication();

            services
                .AddAuthorizationBuilder()
                .AddScopePolicy(
                    Authorization.Policies.Write,
                    Services.Basket,
                    Authorization.Actions.Write,
                    Authorization.Roles.Customer
                )
                .SetDefaultScopePolicy(
                    Services.Basket,
                    Authorization.Actions.Read,
                    Authorization.Roles.Customer
                );

            // Add exception handlers
            services.AddDefaultExceptionHandlers();

            // Configure Mediator
            services
                .AddMediator(options =>
                {
                    options.ServiceLifetime = ServiceLifetime.Scoped;
                    options.Assemblies = [typeof(BasketApiMarker)];
                    options.GenerateTypesAsInternal = true;
                })
                .ApplyDefaultBehaviors()
                .AddScoped<
                    IPipelineBehavior<GetBasketQuery, CustomerBasketDto>,
                    GetBasketPostProcessor
                >()
                .AddScoped<
                    IPipelineBehavior<GetWishlistQuery, WishlistDto>,
                    GetWishlistPostProcessor
                >();

            builder.AddRateLimiting();

            builder.AddRedaction();

            // Add database configuration
            builder
                .AddRedisClientBuilder(Components.Redis, o => o.DisableAutoActivation = false)
                .WithAzureAuthentication();

            builder.AddCaching();
            services.AddIntegrationEventIdempotency();

            services
                .AddOptions<AbandonedBasketOptions>()
                .BindConfiguration(AbandonedBasketOptions.SectionName);

            services.AddSingleton<IBasketRepository, BasketRepository>();
            services.AddSingleton<IWishlistRepository, WishlistRepository>();

            // Configure FluentValidation
            services.AddValidatorsFromAssemblyContaining<BasketApiMarker>(
                includeInternalTypes: true
            );

            // Configure endpoints
            services.AddEndpoints(typeof(BasketApiMarker));
            services
                .AddVersioning()
                .AddGrpc()
                .AddDefaultOpenApi(options =>
                    options
                        .MapVogenTypesInBasketApiMarker()
                        .ApplyOpenApiInfoDefinitions<BasketAppSettings>()
                );

            // Configure gRPC
            builder.AddGrpcServices();

            // Configure ClaimsPrincipal
            services.AddClaimsPrincipal();

            // Configure EventBus
            builder.AddEventBus<BasketApiMarker>(opts =>
            {
                opts.OnException<RedisConnectionException>()
                    .Or<RedisTimeoutException>()
                    .ApplyDefaultTransientRetry();

                // Preserve per-order saga ordering on Kafka by routing all events that
                // expose an OrderId to the same partition.
                opts.MessagePartitioning.ByPropertyNamed("OrderId");
            });
        }
    }
}
