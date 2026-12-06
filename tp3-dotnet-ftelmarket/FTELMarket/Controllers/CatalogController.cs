using FTELMarket.Infrastructure;
using FTELMarket.Infrastructure.Entities;
using FTELMarket.Models;
using FTELMarket.Performance;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FTELMarket.Controllers;

/// <summary>
/// Partie 11 (bonus) : écran « catalogue haute volumétrie ».
/// Tout est fait en base : filtres, tri, agrégats et pagination. Le résultat est
/// projeté directement dans un DTO, sans suivi d'entités.
/// </summary>
[ApiController]
[Route("api/catalog")]
public class CatalogController(FtelMarketDbContext context, LabBench bench) : ControllerBase
{
    private const int MaxPageSize = 100;

    [HttpGet("products")]
    public async Task<ActionResult<CatalogPage>> GetProducts(
        [FromQuery] CatalogQuery query,
        CancellationToken cancellationToken)
    {
        var page = Math.Max(1, query.Page);
        var pageSize = Math.Clamp(query.PageSize, 1, MaxPageSize);

        var totalCount = 0;
        List<CatalogItem> items = [];
        var trackedEntities = 0;

        var run = await bench.RunAsync(async () =>
        {
            var products = context.Products.AsNoTracking().TagWith("Catalogue");

            if (!string.IsNullOrWhiteSpace(query.Search))
            {
                // ILIKE : recherche insensible à la casse côté PostgreSQL.
                var pattern = $"%{query.Search.Trim()}%";
                products = products.Where(p =>
                    EF.Functions.ILike(p.Name, pattern)
                    || (p.Description != null && EF.Functions.ILike(p.Description, pattern)));
            }

            if (query.CategoryId is not null)
            {
                products = products.Where(p => p.CategoryId == query.CategoryId);
            }

            if (query.SellerId is not null)
            {
                products = products.Where(p => p.SellerId == query.SellerId);
            }

            if (query.MinPrice is not null)
            {
                products = products.Where(p => p.Price >= query.MinPrice);
            }

            if (query.MaxPrice is not null)
            {
                products = products.Where(p => p.Price <= query.MaxPrice);
            }

            if (query.InStockOnly)
            {
                products = products.Where(p => p.Stock > 0);
            }

            var sortBy = query.SortBy.ToLowerInvariant();
            var needsReviewStats = query.MinRating is not null || sortBy is "rating" or "reviews";

            // Projection intermédiaire : les agrégats deviennent des colonnes sur lesquelles
            // on peut filtrer et trier sans les recalculer côté .NET.
            var rows = needsReviewStats
                ? WithGroupedReviewStats(products)
                : products.Select(p => new CatalogRow
                {
                    Id = p.Id,
                    Name = p.Name,
                    Price = p.Price,
                    Stock = p.Stock,
                    CreatedAt = p.CreatedAt,
                    CategoryId = p.CategoryId,
                    CategoryName = p.Category!.Name,
                    SellerId = p.SellerId,
                    SellerName = p.Seller != null ? p.Seller.CompanyName : null,
                    AverageRating = p.Reviews.Average(r => (double?)r.Rating),
                    ReviewCount = p.Reviews.Count,
                    QuantitySold = p.OrderLines.Sum(l => (int?)l.Quantity) ?? 0,
                });

            if (query.MinRating is not null)
            {
                rows = rows.Where(r => r.AverageRating >= query.MinRating);
            }

            totalCount = await rows.CountAsync(cancellationToken);

            var desc = query.SortDescending;
            var sorted = sortBy switch
            {
                "name" => desc ? rows.OrderByDescending(r => r.Name) : rows.OrderBy(r => r.Name),
                "price" => desc ? rows.OrderByDescending(r => r.Price) : rows.OrderBy(r => r.Price),
                "stock" => desc ? rows.OrderByDescending(r => r.Stock) : rows.OrderBy(r => r.Stock),
                "rating" => desc ? rows.OrderByDescending(r => r.AverageRating) : rows.OrderBy(r => r.AverageRating),
                "reviews" => desc ? rows.OrderByDescending(r => r.ReviewCount) : rows.OrderBy(r => r.ReviewCount),
                _ => desc ? rows.OrderByDescending(r => r.CreatedAt) : rows.OrderBy(r => r.CreatedAt),
            };

            // Tri secondaire sur l'Id : sans lui, deux pages peuvent se chevaucher.
            items = await sorted
                .ThenBy(r => r.Id)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(r => new CatalogItem(
                    r.Id, r.Name, r.Price, r.Stock, r.CreatedAt,
                    r.CategoryId, r.CategoryName, r.SellerId, r.SellerName,
                    r.AverageRating, r.ReviewCount, r.QuantitySold))
                .ToListAsync(cancellationToken);

            trackedEntities = context.ChangeTracker.Entries().Count();
        });

        var metrics = new CatalogMetrics(
            run.ElapsedMs,
            run.SqlQueryCount,
            items.Count,
            trackedEntities,
            Math.Round(run.AllocatedMo, 2));

        return Ok(new CatalogPage(page, pageSize, totalCount, items, metrics));
    }

    /// <summary>
    /// Variante utilisée quand on filtre ou trie sur la note / le nombre d'avis : les avis
    /// sont agrégés une seule fois (GROUP BY ProductId) puis joints, au lieu d'une
    /// sous-requête corrélée évaluée pour chacun des 100 000 produits.
    /// </summary>
    private IQueryable<CatalogRow> WithGroupedReviewStats(IQueryable<Product> products)
    {
        var reviewStats = context.Reviews
            .GroupBy(r => r.ProductId)
            .Select(g => new
            {
                ProductId = g.Key,
                Average = g.Average(r => (double)r.Rating),
                Count = g.Count(),
            });

        return
            from p in products
            join s in reviewStats on p.Id equals s.ProductId into stats
            from s in stats.DefaultIfEmpty()
            select new CatalogRow
            {
                Id = p.Id,
                Name = p.Name,
                Price = p.Price,
                Stock = p.Stock,
                CreatedAt = p.CreatedAt,
                CategoryId = p.CategoryId,
                CategoryName = p.Category!.Name,
                SellerId = p.SellerId,
                SellerName = p.Seller != null ? p.Seller.CompanyName : null,
                AverageRating = (double?)s.Average,
                ReviewCount = (int?)s.Count ?? 0,
                QuantitySold = p.OrderLines.Sum(l => (int?)l.Quantity) ?? 0,
            };
    }

    // Classe (et non record positionnel) pour qu'EF sache traduire les OrderBy/Where
    // posés après la projection.
    private sealed class CatalogRow
    {
        public int Id { get; init; }
        public string Name { get; init; } = string.Empty;
        public decimal Price { get; init; }
        public int Stock { get; init; }
        public DateTimeOffset CreatedAt { get; init; }
        public int CategoryId { get; init; }
        public string CategoryName { get; init; } = string.Empty;
        public int? SellerId { get; init; }
        public string? SellerName { get; init; }
        public double? AverageRating { get; init; }
        public int ReviewCount { get; init; }
        public int QuantitySold { get; init; }
    }
}
