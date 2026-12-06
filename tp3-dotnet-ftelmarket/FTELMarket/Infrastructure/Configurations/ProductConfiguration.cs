using FTELMarket.Infrastructure.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FTELMarket.Infrastructure.Configurations;

public class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> builder)
    {
        builder
            .Property(entity => entity.Name)
            .IsRequired()
            .HasMaxLength(200);

        builder
            .Property(entity => entity.Description)
            .HasMaxLength(1000);

        builder
            .Property(entity => entity.Reference)
            .HasMaxLength(50);

        // decimal(18,2) : prix exact au centime près.
        builder
            .Property(entity => entity.Price)
            .HasPrecision(18, 2);

        builder
            .Property(entity => entity.CreatedAt)
            .IsRequired();

        builder.ToTable(table =>
        {
            table.HasCheckConstraint("CK_Product_Price", "\"Price\" > 0");
            table.HasCheckConstraint("CK_Product_Stock", "\"Stock\" >= 0");
        });

        builder.HasMany(e => e.Reviews)
            .WithOne(e => e.Product)
            .HasForeignKey(e => e.ProductId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);

        // On garde l'historique des commandes même si le produit est supprimé.
        builder.HasMany(e => e.OrderLines)
            .WithOne(e => e.Product)
            .HasForeignKey(e => e.ProductId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.SetNull);

        // Partie 12 : index pour les filtres par prix et par catégorie.
        // (EF crée déjà un index sur CategoryId car c'est une clé étrangère.)
        builder.HasIndex(e => e.Price);
        builder.HasIndex(e => e.CategoryId);
    }
}
