using BookWorm.SharedKernel.Helpers;

namespace BookWorm.Ordering.Infrastructure.EntityConfigurations;

internal sealed class OrderItemConfiguration : IEntityTypeConfiguration<OrderItem>
{
    public void Configure(EntityTypeBuilder<OrderItem> builder)
    {
        builder.HasKey(e => e.Id);

        builder.Property(p => p.Id).HasDefaultValueSql(UniqueIdentifierHelper.NewUuidV7);

        builder.Property(e => e.BookId).IsRequired();

        builder.Property(e => e.OrderId).IsRequired();

        builder.Property(e => e.Quantity).IsRequired();

        builder.Property(e => e.Price).HasPrecision(18, 2).IsRequired();

        builder.HasIndex(e => new { e.BookId, e.OrderId }).IsUnique();

        builder.HasQueryFilter(e => !e.Order!.IsDeleted);
    }
}
