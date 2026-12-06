namespace FTELMarket.Infrastructure.Entities;

/// <summary>
/// Produit du catalogue, rangé dans une catégorie et publié par un vendeur.
/// </summary>
/// <remarks>
/// Les propriétés de navigation sont virtual pour que les proxies du lazy loading
/// puissent les surcharger.
/// </remarks>
public class Product : EntityId
{
    // Identifiant du produit côté API externe (TP 2).
    public Guid? ExternalId { get; set; }

    public string? Reference { get; set; }

    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    // decimal : représentation exacte en base 10, pas d'erreur d'arrondi
    // binaire comme avec float/double (0.1 + 0.2 != 0.3), indispensable pour de l'argent.
    public decimal Price { get; set; }

    public int Stock { get; set; }

    public int CategoryId { get; set; }

    public virtual Category? Category { get; set; }

    public int? SellerId { get; set; }

    public virtual Seller? Seller { get; set; }

    public virtual ICollection<Review> Reviews { get; set; } = new List<Review>();

    public virtual ICollection<OrderLine> OrderLines { get; set; } = new List<OrderLine>();

    // DateTimeOffset : l'instant est stocké en UTC (timestamptz côté PostgreSQL).
    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset? UpdatedAt { get; set; }

    // Q10 : propriété calculée côté C#, EF ne la mappe sur aucune colonne.
    public bool EstEnPromo => Stock < 10;
}
