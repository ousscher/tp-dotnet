using FTELMarket.Infrastructure.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FTELMarket.Infrastructure.Configurations;

public class SellerConfiguration : IEntityTypeConfiguration<Seller>
{
    public void Configure(EntityTypeBuilder<Seller> builder)
    {
        builder
            .Property(entity => entity.CompanyName)
            .IsRequired()
            .HasMaxLength(200);

        builder
            .Property(entity => entity.Country)
            .IsRequired()
            .HasMaxLength(100);

        // Le vendeur est facultatif sur un produit : s'il disparaît, ses produits restent.
        builder.HasMany(e => e.Products)
            .WithOne(e => e.Seller)
            .HasForeignKey(e => e.SellerId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
