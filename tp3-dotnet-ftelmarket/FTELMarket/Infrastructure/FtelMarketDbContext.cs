using FTELMarket.Infrastructure.Entities;
using Microsoft.EntityFrameworkCore;

namespace FTELMarket.Infrastructure;

public class FtelMarketDbContext(DbContextOptions<FtelMarketDbContext> options) : DbContext(options)
{
    public DbSet<Product> Products => Set<Product>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderLine> OrderLines => Set<OrderLine>();
    public DbSet<Seller> Sellers => Set<Seller>();
    public DbSet<Review> Reviews => Set<Review>();

    // Table de test pour la partie 5 (insertions).
    public DbSet<InsertTest> InsertTests => Set<InsertTest>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Chaque entité a sa classe de configuration dans Infrastructure/Configurations.
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(FtelMarketDbContext).Assembly);
    }
}
