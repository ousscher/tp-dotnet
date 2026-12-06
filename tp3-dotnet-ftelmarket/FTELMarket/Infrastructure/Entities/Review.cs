namespace FTELMarket.Infrastructure.Entities;

/// <summary>
/// Avis laissé par un client sur un produit.
/// </summary>
public class Review : EntityId
{
    // Note de 1 à 5.
    public int Rating { get; set; }

    public string Comment { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }

    public int ProductId { get; set; }

    public virtual Product? Product { get; set; }
}
