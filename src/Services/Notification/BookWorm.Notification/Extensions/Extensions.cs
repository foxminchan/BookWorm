using BookWorm.Chassis.Caching;
using BookWorm.Chassis.EventBus.Idempotency;
using BookWorm.Chassis.EventBus.Wolverine;
using BookWorm.Chassis.Logging;
using BookWorm.Chassis.OpenTelemetry;
using BookWorm.Notification.Infrastructure.Senders.MailKit;
using StackExchange.Redis;
using Wolverine.ErrorHandling;

namespace BookWorm.Notification.Extensions;

internal static class Extensions
{
    extension(IHostApplicationBuilder builder)
    {
        public void AddApplicationServices()
        {
            var services = builder.Services;

            services.AddActivityScope();

            builder.AddRedaction();

            // Configure Redis Cache
            builder
                .AddRedisClientBuilder(Components.Redis, o => o.DisableAutoActivation = false)
                .WithAzureAuthentication();

            builder.AddCaching();
            services.AddIntegrationEventIdempotency();

            builder.AddMailResiliencePipeline();

            services.AddSingleton<IRenderer, MjmlTemplateRenderer>();

            builder.AddMailKitClient(
                builder.Environment.IsDevelopment() ? Components.MailPit : Components.Email
            );

            builder.AddEventBus<INotificationApiMarker>(opts =>
            {
                opts.OnException<RedisConnectionException>()
                    .Or<RedisTimeoutException>()
                    .ApplyDefaultTransientRetry();

                opts.MessagePartitioning.ByPropertyNamed(nameof(OrderId));
            });
        }
    }
}
