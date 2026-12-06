using FTELMarket.Infrastructure.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FTELMarket.Infrastructure.Configurations;

/// <summary>
/// OrderLine fait le lien N-N entre Order et Product, mais porte ses propres données
/// (quantité, prix). On la déclare donc comme une vraie entité avec deux relations 1-N
/// plutôt qu'avec UsingEntity, réservé aux tables de jointure sans données.
/// </summary>
public class OrderLineConfiguration : IEntityTypeConfiguration<OrderLine>
{
    public void Configure(EntityTypeBuilder<OrderLine> builder)
    {
        builder.Property(e => e.ProductReference).IsRequired().HasMaxLength(50);
        builder.Property(e => e.UnitPrice).HasPrecision(18, 2);

        builder.HasOne(e => e.Order)
            .WithMany(e => e.Lines)
            .HasForeignKey(e => e.OrderId);

        builder.HasOne(e => e.Product)
            .WithMany(e => e.OrderLines)
            .HasForeignKey(e => e.ProductId);
    }
}
