namespace FTELMarket.Infrastructure.Entities;

/// <summary>
/// Vendeur (entreprise) qui publie des produits sur la marketplace.
/// </summary>
public class Seller : EntityId
{
    public string CompanyName { get; set; } = string.Empty;

    public string Country { get; set; } = string.Empty;

    public virtual ICollection<Product> Products { get; set; } = new List<Product>();
}
