using System.ComponentModel.DataAnnotations;

namespace FTELMarket.Models;

/// <summary>
/// Paramètres de GET /api/catalog/products (partie 11).
/// </summary>
public class CatalogQuery
{
    [Range(1, int.MaxValue)]
    public int Page { get; set; } = 1;

    // Borné à 100 dans le contrôleur.
    public int PageSize { get; set; } = 20;

    public string? Search { get; set; }

    public int? CategoryId { get; set; }

    public int? SellerId { get; set; }

    public decimal? MinPrice { get; set; }

    public decimal? MaxPrice { get; set; }

    public bool InStockOnly { get; set; }

    [Range(1, 5)]
    public double? MinRating { get; set; }

    /// <summary>name, price, stock, date, rating, reviews</summary>
    public string SortBy { get; set; } = "date";

    public bool SortDescending { get; set; }
}

public record CatalogItem(
    int Id,
    string Name,
    decimal Price,
    int Stock,
    DateTimeOffset CreatedAt,
    int CategoryId,
    string CategoryName,
    int? SellerId,
    string? SellerName,
    double? AverageRating,
    int ReviewCount,
    int QuantitySold);

public record CatalogMetrics(
    long ElapsedMs,
    int SqlQueryCount,
    int RowsReturned,
    int TrackedEntities,
    double AllocatedMo);

public record CatalogPage(
    int Page,
    int PageSize,
    int TotalCount,
    IReadOnlyList<CatalogItem> Items,
    CatalogMetrics Metrics);
