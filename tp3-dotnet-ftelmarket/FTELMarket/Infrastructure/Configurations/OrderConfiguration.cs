using FTELMarket.Infrastructure.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FTELMarket.Infrastructure.Configurations;

public class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> builder)
    {
        builder.Property(e => e.Id).ValueGeneratedNever();

        builder.Property(e => e.OrderNumber).IsRequired().HasMaxLength(50);
        builder.HasIndex(e => e.OrderNumber).IsUnique();

        builder.Property(e => e.Status).IsRequired().HasMaxLength(20);

        builder.HasOne(e => e.Customer)
            .WithMany(e => e.Orders)
            .HasForeignKey(e => e.CustomerId);

        // Les lignes n'existent pas sans leur commande.
        builder.HasMany(e => e.Lines)
            .WithOne(e => e.Order)
            .HasForeignKey(e => e.OrderId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);
    }
}
