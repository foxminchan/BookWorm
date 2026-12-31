using BookWorm.SharedKernel.Helpers;

namespace BookWorm.Ordering.WebHooks.Infrastructure.EntityConfigurations;

internal sealed class WebhookSubscriptionConfiguration
    : IEntityTypeConfiguration<WebhookSubscription>
{
    public void Configure(EntityTypeBuilder<WebhookSubscription> builder)
    {
        builder.HasKey(e => e.Id);

        builder.Property(e => e.Id).HasDefaultValueSql(UniqueIdentifierHelper.NewUuidV7);

        builder.Property(e => e.Name).IsRequired().HasMaxLength(DataSchemaLength.Large);

        builder.Property(e => e.TargetUrl).IsRequired().HasMaxLength(DataSchemaLength.SuperLarge);

        builder
            .Property(e => e.SigningSecret)
            .IsRequired()
            .HasMaxLength(DataSchemaLength.ExtraLarge);

        builder.Property(e => e.PreviousSigningSecret).HasMaxLength(DataSchemaLength.ExtraLarge);

        builder.Property(e => e.IsActive).IsRequired().HasDefaultValue(true);

        builder.Property(e => e.ConsecutiveFailureCount).IsRequired().HasDefaultValue(0);

        builder.Property(e => e.DisabledReason).HasMaxLength(DataSchemaLength.Max);

        builder.PrimitiveCollection(e => e.EventTypes).HasColumnName("event_types").IsRequired();

        builder.Property(e => e.RowVersion).IsRowVersion();

        builder
            .HasMany<WebhookDelivery>()
            .WithOne()
            .HasForeignKey(d => d.SubscriptionId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
