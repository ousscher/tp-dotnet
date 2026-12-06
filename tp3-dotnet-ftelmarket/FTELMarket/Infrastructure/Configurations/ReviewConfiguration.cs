using FTELMarket.Infrastructure.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FTELMarket.Infrastructure.Configurations;

public class ReviewConfiguration : IEntityTypeConfiguration<Review>
{
    public void Configure(EntityTypeBuilder<Review> builder)
    {
        builder
            .Property(entity => entity.Comment)
            .IsRequired();

        builder.ToTable(table =>
            table.HasCheckConstraint("CK_Review_Rating", "\"Rating\" BETWEEN 1 AND 5"));

        builder.HasOne(e => e.Product)
            .WithMany(e => e.Reviews)
            .HasForeignKey(e => e.ProductId);
    }
}
