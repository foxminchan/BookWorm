using BookWorm.SharedKernel.Helpers;

namespace BookWorm.Ordering.WebHooks.Infrastructure.EntityConfigurations;

internal sealed class WebhookDeliveryConfiguration : IEntityTypeConfiguration<WebhookDelivery>
{
    public void Configure(EntityTypeBuilder<WebhookDelivery> builder)
    {
        builder.HasKey(e => e.Id);

        builder.Property(e => e.Id).HasDefaultValueSql(UniqueIdentifierHelper.NewUuidV7);

        builder.Property(e => e.SubscriptionId).IsRequired();

        builder.Property(e => e.EventId).IsRequired().HasMaxLength(DataSchemaLength.Large);

        builder.Property(e => e.EventType).IsRequired().HasMaxLength(DataSchemaLength.Medium);

        builder.Property(e => e.Payload).IsRequired();

        builder.Property(e => e.Status).IsRequired();

        builder.Property(e => e.AttemptCount).IsRequired();

        builder.Property(e => e.LastError).HasMaxLength(DataSchemaLength.Max);

        builder.Property(e => e.RowVersion).IsRowVersion();

        builder.HasIndex(e => new { e.SubscriptionId, e.EventId }).IsUnique();

        builder.HasIndex(e => new { e.SubscriptionId, e.CreatedAt });
    }
}
