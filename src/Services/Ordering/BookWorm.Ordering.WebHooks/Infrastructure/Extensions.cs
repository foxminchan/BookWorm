using BookWorm.Chassis.Data.EF;
using BookWorm.Chassis.Data.Repository;

namespace BookWorm.Ordering.WebHooks.Infrastructure;

internal static class Extensions
{
    extension(IHostApplicationBuilder builder)
    {
        public void AddPersistenceServices()
        {
            var services = builder.Services;

            builder.AddAzurePostgresDbContext<WebHooksDbContext>(Components.Database.WebHooks, _ =>
            {
                services.AddMigration<WebHooksDbContext>();
                services.AddRepositories(typeof(WebHooksApiMarker));
            });
        }
    }
}
