using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BookWorm.Rating.Infrastructure.EntityConfigurations;

internal sealed class VerifiedPurchaseConfiguration : IEntityTypeConfiguration<VerifiedPurchase>
{
    public void Configure(EntityTypeBuilder<VerifiedPurchase> builder)
    {
        builder.ToContainer(Components.Container.VerifiedPurchases);

        builder.HasNoDiscriminator();

        builder.HasKey(e => e.Id);

        builder.HasPartitionKey(e => e.BookId);

        builder.Property(e => e.Id).ToJsonProperty("id");

        builder.Property(e => e.BookId).ToJsonProperty("bookId");

        builder.Property(e => e.UserId).ToJsonProperty("userId");

        builder.Property(e => e.OrderId).ToJsonProperty("orderId");

        builder.Property(e => e.PurchasedAt).ToJsonProperty("purchasedAt");
    }
}
