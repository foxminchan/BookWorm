using BookWorm.Chassis.Data.Repository;
using BookWorm.Chassis.EventBus.Wolverine;
using Wolverine.EntityFrameworkCore;

namespace BookWorm.Ordering.WebHooks.Infrastructure;

internal sealed class WebHooksDbContext(DbContextOptions<WebHooksDbContext> options)
    : DbContext(options),
        IUnitOfWork
{
    public DbSet<WebhookSubscription> Subscriptions => Set<WebhookSubscription>();
    public DbSet<WebhookDelivery> Deliveries => Set<WebhookDelivery>();

    public async Task<bool> SaveEntitiesAsync(CancellationToken cancellationToken = default)
    {
        await SaveChangesAsync(cancellationToken);
        return true;
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.RegisterAllInWebHooksApiMarker();
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.MapWolverineEnvelopeStorage(WolverineHostExtensions.SchemaName);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(WebHooksDbContext).Assembly);
    }
}
