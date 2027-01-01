using BookWorm.Chassis.Caching;
using BookWorm.Chassis.Data.EF;
using BookWorm.Chassis.Data.Repository;

namespace BookWorm.Ordering.Infrastructure;

internal static class Extensions
{
    extension(IHostApplicationBuilder builder)
    {
        public void AddPersistenceServices()
        {
            var services = builder.Services;

            // Add database configuration
            builder.AddAzurePostgresDbContext<OrderingDbContext>(Components.Database.Ordering, _ =>
            {
                services.AddMigration<OrderingDbContext>();

                services.AddRepositories(typeof(OrderingApiMarker));
            });

            // Configure EventStore
            builder.AddEventStore(storeOptions =>
            {
                storeOptions.ConfigureOrders();
                storeOptions.Projections.DaemonLockId = 44444;

                // Auto-create and patch Marten schemas in development
                if (builder.Environment.IsDevelopment())
                {
                    storeOptions.AutoCreateSchemaObjects = AutoCreate.All;
                }
            });

            // Configure Redis
            builder
                .AddRedisClientBuilder(Components.Redis, o => o.DisableAutoActivation = false)
                .WithAzureAuthentication();

            builder.AddCaching();
        }
    }

    extension(StoreOptions options)
    {
        private void ConfigureOrders()
        {
            // Snapshots
            options.Projections.LiveStreamAggregation<OrderSummary>();
            options.Projections.Add<OrderSummaryViewProjection>(ProjectionLifecycle.Async);
        }
    }
}
