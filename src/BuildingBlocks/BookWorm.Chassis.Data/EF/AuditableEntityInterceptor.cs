using BookWorm.SharedKernel.SeedWork;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace BookWorm.Chassis.Data.EF;

internal sealed class AuditableEntityInterceptor(TimeProvider timeProvider) : SaveChangesInterceptor
{
    public override InterceptionResult<int> SavingChanges(
        DbContextEventData eventData,
        InterceptionResult<int> result
    )
    {
        UpdateAuditTimestamps(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default
    )
    {
        UpdateAuditTimestamps(eventData.Context);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    private void UpdateAuditTimestamps(DbContext? context)
    {
        if (context is null)
        {
            return;
        }

        var utcNow = timeProvider.GetUtcNow().UtcDateTime;

        foreach (var entry in context.ChangeTracker.Entries())
        {
            if (entry.State == EntityState.Deleted && entry.Entity is ISoftDelete softDelete)
            {
                entry.State = EntityState.Modified;
                softDelete.Delete();
            }

            switch (entry.State)
            {
                case EntityState.Added:
                    SetCreatedAtIfDefault(entry, utcNow);
                    break;

                case EntityState.Modified:
                    ProtectCreatedAt(entry);
                    SetLastModifiedAt(entry, utcNow);
                    break;
            }
        }
    }

    private static void SetCreatedAtIfDefault(EntityEntry entry, DateTime utcNow)
    {
        var createdAtProp = entry.Metadata.FindProperty(nameof(AuditableEntity.CreatedAt));
        if (
            createdAtProp is not null
            && createdAtProp.ClrType == typeof(DateTime)
            && entry.Property(createdAtProp).CurrentValue is DateTime current
            && current == default
        )
        {
            entry.Property(createdAtProp).CurrentValue = utcNow;
        }
    }

    private static void ProtectCreatedAt(EntityEntry entry)
    {
        var createdAtProp = entry.Metadata.FindProperty(nameof(AuditableEntity.CreatedAt));
        if (createdAtProp is not null)
        {
            entry.Property(createdAtProp).IsModified = false;
        }
    }

    private static void SetLastModifiedAt(EntityEntry entry, DateTime utcNow)
    {
        var lastModifiedProp = entry.Metadata.FindProperty(nameof(AuditableEntity.LastModifiedAt));
        if (lastModifiedProp is not null && lastModifiedProp.ClrType == typeof(DateTime?))
        {
            entry.Property(lastModifiedProp).CurrentValue = utcNow;
        }
    }
}
