using BookWorm.SharedKernel.Helpers;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BookWorm.Catalog.Infrastructure.EntityConfigurations;

internal sealed class StockAlertConfiguration : IEntityTypeConfiguration<StockAlert>
{
    public void Configure(EntityTypeBuilder<StockAlert> builder)
    {
        builder.ToTable("stock_alerts");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id).HasDefaultValueSql(UniqueIdentifierHelper.NewUuidV7);

        builder.Property(x => x.BookId).IsRequired();

        builder.Property(x => x.UserId).HasMaxLength(DataSchemaLength.Large).IsRequired();

        builder.Property(x => x.FullName).HasMaxLength(DataSchemaLength.Large);

        builder.Property(x => x.Email).HasMaxLength(DataSchemaLength.ExtraLarge).IsRequired();

        builder.Property(x => x.CreatedAt).HasDefaultValueSql(DateTimeHelper.SqlUtcNow);

        builder.Property(x => x.NotifiedAt);

        builder.Ignore(x => x.IsPending);

        builder
            .HasOne<Book>()
            .WithMany()
            .HasForeignKey(x => x.BookId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(x => new { x.BookId, x.UserId }).IsUnique();

        builder.HasIndex(x => x.BookId).HasFilter("notified_at IS NULL");
    }
}
