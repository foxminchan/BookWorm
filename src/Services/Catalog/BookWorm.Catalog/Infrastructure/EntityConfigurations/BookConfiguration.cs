using BookWorm.SharedKernel.Helpers;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BookWorm.Catalog.Infrastructure.EntityConfigurations;

internal sealed class BookConfiguration : IEntityTypeConfiguration<Book>
{
    public void Configure(EntityTypeBuilder<Book> builder)
    {
        builder.HasKey(x => x.Id);

        builder.Property(p => p.Id).HasDefaultValueSql(UniqueIdentifierHelper.NewUuidV7);

        builder.Property(p => p.Name).HasMaxLength(DataSchemaLength.Medium).IsRequired();

        builder.Property(p => p.Description).HasMaxLength(DataSchemaLength.Max).IsRequired();

        builder.Property(x => x.Image).HasMaxLength(DataSchemaLength.ExtraLarge);

        builder.ComplexProperty(
            p => p.Price,
            e =>
            {
                e.IsRequired();
                e.Property(p => p.DiscountPrice).HasPrecision(18, 2);
                e.Property(p => p.OriginalPrice).HasPrecision(18, 2).IsRequired();
            }
        );

        builder.Property(p => p.AverageRating).HasDefaultValue(0.0);

        builder.Property(p => p.StockQuantity).HasDefaultValue(Book.DefaultStockQuantity);

        builder.Property(p => p.CreatedAt).HasDefaultValueSql(DateTimeHelper.SqlUtcNow);

        builder.Property(p => p.LastModifiedAt).HasDefaultValueSql(DateTimeHelper.SqlUtcNow);

        builder.Property(p => p.RowVersion).IsRowVersion();

        builder
            .HasOne(x => x.Category)
            .WithMany()
            .HasForeignKey(x => x.CategoryId)
            .OnDelete(DeleteBehavior.SetNull);

        builder
            .HasOne(x => x.Publisher)
            .WithMany()
            .HasForeignKey(x => x.PublisherId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasIndex(p => p.Name).HasFilter("is_deleted = false");

        builder.HasIndex(p => p.Status).HasFilter("is_deleted = false");

        builder.HasQueryFilter(x => !x.IsDeleted);
    }
}
