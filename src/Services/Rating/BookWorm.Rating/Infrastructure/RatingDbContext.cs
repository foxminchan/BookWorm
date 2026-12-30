using System.Net;
using BookWorm.Chassis.Data.Repository;
using Microsoft.Azure.Cosmos;

namespace BookWorm.Rating.Infrastructure;

internal sealed class RatingDbContext(DbContextOptions<RatingDbContext> options)
    : DbContext(options),
        IUnitOfWork
{
    public DbSet<Feedback> Feedbacks => Set<Feedback>();
    public DbSet<VerifiedPurchase> VerifiedPurchases => Set<VerifiedPurchase>();

    public async Task<bool> SaveEntitiesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            await SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException ex)
            when (ex.InnerException is CosmosException { StatusCode: HttpStatusCode.Conflict }
                && ex.Entries.Any(static e => e.Entity is Feedback)
            )
        {
            throw new InvalidOperationException(
                "A feedback from this author already exists for this book.",
                ex
            );
        }
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.RegisterAllInRatingApiMarker();
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(RatingDbContext).Assembly);
    }
}
