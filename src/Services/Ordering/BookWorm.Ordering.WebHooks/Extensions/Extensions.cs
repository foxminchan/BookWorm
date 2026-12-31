using BookWorm.Chassis.Data.Exceptions;
using BookWorm.Chassis.Endpoints.OpenApi.Transformers;
using BookWorm.Chassis.EventBus.Wolverine;
using BookWorm.Chassis.Utilities.Configurations;
using BookWorm.Ordering.WebHooks.Configurations;
using BookWorm.Ordering.WebHooks.Infrastructure.Delivery;
using BookWorm.ServiceDefaults.Cors;
using Wolverine.ErrorHandling;

namespace BookWorm.Ordering.WebHooks.Extensions;

internal static class Extensions
{
    extension(IHostApplicationBuilder builder)
    {
        public void AddApplicationServices()
        {
            var services = builder.Services;

            builder.AddDefaultCors();

            builder.AddAppSettings<WebHooksAppSettings>();

            builder.AddSecurityServices();

            services.AddDefaultExceptionHandlers(s => s.AddConcurrencyExceptionHandler());

            services.AddCqrsInfrastructure();

            builder.AddRateLimiting();

            builder.AddRedaction();

            builder.AddPersistenceServices();

            builder.AddWebhookDeliveryServices();

            services.AddEndpoints(typeof(WebHooksApiMarker));
            services
                .AddVersioning()
                .AddDefaultOpenApi(options =>
                    options
                        .MapVogenTypesInWebHooksApiMarker()
                        .ApplyOpenApiInfoDefinitions<WebHooksAppSettings>()
                        .AddDocumentTransformer<OutboundWebhooksDocumentTransformer>()
                );

            builder.AddEventBus<WebHooksApiMarker>(opts =>
            {
                opts.UseEntityFrameworkCoreOutbox(
                    builder.Configuration,
                    Components.Database.WebHooks
                );

                opts.OnException<WebhookDeliveryException>(ex => ex.IsRetryable)
                    .RetryWithCooldown(
                        TimeSpan.FromSeconds(1),
                        TimeSpan.FromSeconds(5),
                        TimeSpan.FromSeconds(15)
                    )
                    .WithFullJitter()
                    .Then.MoveToErrorQueue();

                opts.OnException<WebhookDeliveryException>(ex => !ex.IsRetryable)
                    .MoveToErrorQueue();

                opts.MessagePartitioning.ByPropertyNamed("OrderId");
            });
        }
    }
}
