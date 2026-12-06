namespace FTELMarket.Infrastructure.Entities;

/// <summary>
/// Ligne d'une commande : un produit, une quantité et le prix payé.
/// </summary>
public class OrderLine : EntityId
{
    public Guid OrderId { get; set; }

    public virtual Order? Order { get; set; }

    public Guid ProductExternalId { get; set; }

    // Nullable : une ligne synchronisée depuis l'API externe peut référencer
    // un produit pas encore présent chez nous.
    public int? ProductId { get; set; }

    public virtual Product? Product { get; set; }

    public string ProductReference { get; set; } = string.Empty;

    public int Quantity { get; set; }

    public decimal UnitPrice { get; set; }
}
