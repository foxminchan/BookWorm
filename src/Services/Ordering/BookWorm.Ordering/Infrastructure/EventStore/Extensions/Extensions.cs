using BookWorm.Ordering.Infrastructure.EventStore.Configs;
using BookWorm.Ordering.Infrastructure.EventStore.Diagnostic;
using BookWorm.Ordering.Infrastructure.EventStore.Exceptions;
using BookWorm.Ordering.Infrastructure.EventStore.Subscriptions;
using JasperFx.CodeGeneration;
using Marten.Events.Daemon;

namespace BookWorm.Ordering.Infrastructure.EventStore.Extensions;

internal static class Extensions
{
    extension(IHostApplicationBuilder builder)
    {
        public void AddEventStore(
            Action<StoreOptions>? configureStore = null,
            Action<MartenServiceCollectionExtensions.MartenConfigurationExpression>? configureMarten =
                null,
            bool disableAsyncDaemon = false
        )
        {
            var services = builder.Services;
            var martenConfig = builder.Configuration.Get<MartenConfigs>() ?? new MartenConfigs();

            builder.AddNpgsqlDataSource(Components.Database.Ordering);

            var config = services
                .AddMarten(_ => StoreConfigs.SetStoreOptions(martenConfig, configureStore))
                .UseNpgsqlDataSource()
                .UseLightweightSessions()
                .ApplyAllDatabaseChangesOnStartup();

            if (!disableAsyncDaemon)
            {
                config
                    .AddAsyncDaemon(martenConfig.DaemonMode)
                    .AddSubscriptionWithServices<MartenEventPublisher>(ServiceLifetime.Singleton);
            }

            configureMarten?.Invoke(config);

            // In a "Production" environment, we keep Auto codegen and CreateOrUpdate
            // because BookWorm does not pre-generate CritterStack types at build time.
            services.CritterStackDefaults(x =>
            {
                x.Production.GeneratedCodeMode = TypeLoadMode.Auto;
                x.Production.ResourceAutoCreate = AutoCreate.CreateOrUpdate;
            });

            services.AddExceptionHandler<EventStoreConcurrencyExceptionHandler>();

            services
                .AddOpenTelemetry()
                .WithMetrics(t => t.AddMeter(TelemetryTags.ActivityName))
                .WithTracing(t => t.AddSource(TelemetryTags.ActivityName));

            services
                .AddHealthChecks()
                .AddMartenAsyncDaemonHealthCheck(500, TimeSpan.FromSeconds(30));
        }
    }
}
