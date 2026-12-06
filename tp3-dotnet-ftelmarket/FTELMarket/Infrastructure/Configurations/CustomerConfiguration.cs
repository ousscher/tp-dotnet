using FTELMarket.Infrastructure.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FTELMarket.Infrastructure.Configurations;

public class CustomerConfiguration : IEntityTypeConfiguration<Customer>
{
    public void Configure(EntityTypeBuilder<Customer> builder)
    {
        // Le Guid est fourni par l'application (ou l'API externe), pas par la base.
        builder.Property(e => e.Id).ValueGeneratedNever();

        builder.Property(e => e.FirstName).IsRequired().HasMaxLength(100);
        builder.Property(e => e.LastName).IsRequired().HasMaxLength(100);
        builder.Property(e => e.Email).IsRequired().HasMaxLength(256);
        builder.Property(e => e.City).IsRequired().HasMaxLength(100);

        // Colonne calculée : PostgreSQL la recalcule à chaque écriture (GENERATED ALWAYS ... STORED).
        builder
            .Property(e => e.FullName)
            .HasMaxLength(201)
            .HasComputedColumnSql("\"FirstName\" || ' ' || \"LastName\"", stored: true);

        builder.HasMany(e => e.Orders)
            .WithOne(e => e.Customer)
            .HasForeignKey(e => e.CustomerId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict);
    }
}
