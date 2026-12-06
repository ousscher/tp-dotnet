using FTELMarket.Infrastructure.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FTELMarket.Infrastructure.Configurations;

public class InsertTestConfiguration : IEntityTypeConfiguration<InsertTest>
{
    public void Configure(EntityTypeBuilder<InsertTest> builder)
    {
        builder.Property(e => e.Label).IsRequired().HasMaxLength(100);
    }
}
