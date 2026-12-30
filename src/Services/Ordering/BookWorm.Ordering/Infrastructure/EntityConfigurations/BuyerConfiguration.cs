using BookWorm.SharedKernel.Helpers;

namespace BookWorm.Ordering.Infrastructure.EntityConfigurations;

internal sealed class BuyerConfiguration : IEntityTypeConfiguration<Buyer>
{
    public void Configure(EntityTypeBuilder<Buyer> builder)
    {
        builder.HasKey(e => e.Id);

        builder.Property(p => p.Id).HasDefaultValueSql(UniqueIdentifierHelper.NewUuidV7);

        builder.Property(e => e.Name).IsRequired().HasMaxLength(DataSchemaLength.Small);

        builder.Property(e => e.Email).HasMaxLength(DataSchemaLength.ExtraLarge);

        builder.ComplexProperty(
            p => p.Address,
            e =>
            {
                e.IsRequired();
                e.UsePropertyAccessMode(PropertyAccessMode.Property);
                e.Property(p => p.Street).HasMaxLength(DataSchemaLength.Medium).IsRequired();
                e.Property(p => p.City).HasMaxLength(DataSchemaLength.Medium).IsRequired();
                e.Property(p => p.Province).HasMaxLength(DataSchemaLength.Medium).IsRequired();
            }
        );

        builder
            .HasMany(e => e.Orders)
            .WithOne(e => e.Buyer)
            .HasForeignKey(e => e.BuyerId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
