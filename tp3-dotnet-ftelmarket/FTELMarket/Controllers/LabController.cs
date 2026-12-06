using EFCore.BulkExtensions;
using FTELMarket.Infrastructure;
using FTELMarket.Infrastructure.Entities;
using FTELMarket.Performance;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FTELMarket.Controllers;

/// <summary>
/// Endpoints « laboratoire » du TP3. Chaque endpoint lance une ou plusieurs variantes
/// d'une même requête et renvoie les mesures de LabBench (temps, nb de requêtes SQL,
/// colonnes, mémoire allouée) pour pouvoir les comparer.
/// </summary>
[ApiController]
[Route("api/lab")]
public class LabController(FtelMarketDbContext context, LabBench bench, DataSeeder seeder) : ControllerBase
{
    // ---------------------------------------------------------------------
    // Partie 4 : réinitialisation du jeu de données
    // ---------------------------------------------------------------------

    [HttpPost("reseed")]
    public async Task<IActionResult> Reseed(CancellationToken cancellationToken)
    {
        await seeder.SeedAsync(reset: true, cancellationToken);
        return NoContent();
    }

    // ---------------------------------------------------------------------
    // Partie 5 : stratégies d'insertion
    // ---------------------------------------------------------------------

    private const int InsertCount = 20_000;
    private const int InsertCountLoop = 1_000;

    [HttpPost("insert/{strategy}")]
    public async Task<ActionResult<object>> Insert(string strategy, CancellationToken cancellationToken)
    {
        await TruncateInsertTestsAsync(cancellationToken);
        await bench.WarmupAsync(cancellationToken);

        LabRun run;
        int rows;

        switch (strategy)
        {
            // (a) un aller-retour SQL par ligne
            case "loop-save":
                rows = InsertCountLoop;
                run = await bench.RunAsync(async () =>
                {
                    foreach (var item in BuildItems(rows))
                    {
                        await context.InsertTests.AddAsync(item, cancellationToken);
                        await context.SaveChangesAsync(cancellationToken);
                    }
                });
                break;

            // (b) on ajoute tout au change tracker puis un seul SaveChanges
            case "loop-add":
                rows = InsertCount;
                run = await bench.RunAsync(async () =>
                {
                    foreach (var item in BuildItems(rows))
                    {
                        await context.InsertTests.AddAsync(item, cancellationToken);
                    }

                    await context.SaveChangesAsync(cancellationToken);
                });
                break;

            // (b') même chose avec AddRange
            case "add-range":
                rows = InsertCount;
                run = await bench.RunAsync(async () =>
                {
                    await context.InsertTests.AddRangeAsync(BuildItems(rows), cancellationToken);
                    await context.SaveChangesAsync(cancellationToken);
                });
                break;

            // (c) COPY PostgreSQL via EFCore.BulkExtensions
            case "bulk":
                rows = InsertCount;
                run = await bench.RunAsync(async () =>
                {
                    await context.BulkInsertAsync(BuildItems(rows), cancellationToken: cancellationToken);
                    await context.SaveChangesAsync(cancellationToken);
                });
                break;

            default:
                return BadRequest(new { message = "Stratégies : loop-save, loop-add, add-range, bulk." });
        }

        var inserted = await context.InsertTests.CountAsync(cancellationToken);

        return Ok(new
        {
            strategy,
            rows,
            inserted,
            msPerRow = (double)run.ElapsedMs / rows,
            run.ElapsedMs,
            run.SqlQueryCount,
            run.AllocatedMo,
            sample = run.SqlStatements.Take(2).Select(Shorten),
        });
    }

    private static List<InsertTest> BuildItems(int count) =>
        Enumerable.Range(1, count)
            .Select(i => new InsertTest
            {
                Label = $"Ligne {i}",
                Value = i,
                CreatedAt = DateTimeOffset.UtcNow,
            })
            .ToList();

    private Task TruncateInsertTestsAsync(CancellationToken cancellationToken) =>
        context.Database.ExecuteSqlRawAsync(
            "TRUNCATE TABLE \"InsertTests\" RESTART IDENTITY;", cancellationToken);

    // ---------------------------------------------------------------------
    // Partie 6 : IEnumerable vs IQueryable
    // ---------------------------------------------------------------------

    // 6.1 : filtre en mémoire vs filtre en base
    [HttpGet("enumerable-vs-queryable")]
    public async Task<ActionResult<object>> EnumerableVsQueryable(CancellationToken cancellationToken)
    {
        await bench.WarmupAsync(cancellationToken);

        int countA = 0, countB = 0;

        var listThenFilter = await bench.RunAsync(async () =>
        {
            IEnumerable<Product> productsA = await context.Products.ToListAsync(cancellationToken);
            var expensiveA = productsA.Where(p => p.Price > 1500).ToList();
            countA = expensiveA.Count;
        });

        var queryableFilter = await bench.RunAsync(async () =>
        {
            IQueryable<Product> productsB = context.Products;
            var expensiveB = await productsB.Where(p => p.Price > 1500).ToListAsync(cancellationToken);
            countB = expensiveB.Count;
        });

        return Ok(new
        {
            listThenFilter = Describe(listThenFilter, countA),
            queryableFilter = Describe(queryableFilter, countB),
        });
    }

    // 6.2 : AsEnumerable au milieu d'une requête
    [HttpGet("as-enumerable-count")]
    public async Task<ActionResult<object>> AsEnumerableCount(CancellationToken cancellationToken)
    {
        await bench.WarmupAsync(cancellationToken);

        int countA = 0, countB = 0;

        var mixed = await bench.RunAsync(() =>
        {
            countA = context.Products
                .Where(p => p.Price > 1500)
                .AsEnumerable()
                .Count(p => p.Stock > 0);
            return Task.CompletedTask;
        });

        var allInDatabase = await bench.RunAsync(async () =>
        {
            countB = await context.Products
                .Where(p => p.Price > 1500)
                .CountAsync(p => p.Stock > 0, cancellationToken);
        });

        return Ok(new
        {
            mixed = Describe(mixed, countA),
            allInDatabase = Describe(allInDatabase, countB),
        });
    }

    // 6.3 : exécution différée
    private IEnumerable<Product> GetAllWithStock()
    {
        return context.Products
            .Where(p => p.Stock > 0);
    }

    [HttpGet("deferred-execution")]
    public async Task<ActionResult<object>> DeferredExecution(CancellationToken cancellationToken)
    {
        await bench.WarmupAsync(cancellationToken);

        int count2 = 0, count3 = 0, count4 = 0;
        IEnumerable<Product>? test1 = null;

        var run1 = await bench.RunAsync(() =>
        {
            test1 = GetAllWithStock();
            return Task.CompletedTask;
        });

        var run2 = await bench.RunAsync(() =>
        {
            var test2 = GetAllWithStock().ToList();
            count2 = test2.Count;
            return Task.CompletedTask;
        });

        var run3 = await bench.RunAsync(() =>
        {
            var test3 = context.Products.AsEnumerable()
                .Where(p => p.Stock > 0)
                .ToList();
            count3 = test3.Count;
            return Task.CompletedTask;
        });

        var run4 = await bench.RunAsync(() =>
        {
            var test4 = context.Products.ToList()
                .Where(p => p.Stock > 0)
                .ToList();
            count4 = test4.Count;
            return Task.CompletedTask;
        });

        return Ok(new
        {
            test1 = new { run1.ElapsedMs, run1.SqlQueryCount, type = test1?.GetType().Name },
            test2 = Describe(run2, count2),
            test3 = Describe(run3, count3),
            test4 = Describe(run4, count4),
        });
    }

    // 6.4.1 : méthode C# dans un Where
    private static bool EstEnPromo(Product p) => p.Stock < 10;

    [HttpGet("promo/method")]
    public async Task<ActionResult<object>> PromoMethod(CancellationToken cancellationToken)
    {
        try
        {
            var products = await context.Products.Where(p => EstEnPromo(p)).ToListAsync(cancellationToken);
            return Ok(new { count = products.Count });
        }
        catch (InvalidOperationException exception)
        {
            return Ok(new { error = exception.GetType().Name, exception.Message });
        }
    }

    // 6.4.2 : propriété calculée non mappée dans un Where
    [HttpGet("promo/property")]
    public async Task<ActionResult<object>> PromoProperty(CancellationToken cancellationToken)
    {
        try
        {
            var products = await context.Products.Where(p => p.EstEnPromo).ToListAsync(cancellationToken);
            return Ok(new { count = products.Count });
        }
        catch (InvalidOperationException exception)
        {
            return Ok(new { error = exception.GetType().Name, exception.Message });
        }
    }

    // ---------------------------------------------------------------------
    // Partie 7 : chargement des relations
    // ---------------------------------------------------------------------

    [HttpGet("loading/lazy")]
    public async Task<ActionResult<object>> LazyLoading(CancellationToken cancellationToken)
    {
        await bench.WarmupAsync(cancellationToken);

        var lines = 0;
        var run = await bench.RunAsync(async () =>
        {
            var products = await context.Products.Take(200).ToListAsync(cancellationToken);
            foreach (var p in products)
            {
                Console.WriteLine($"{p.Name} - {p.Category?.Name} - {p.Seller?.CompanyName} - {p.Reviews.Count} avis");
                lines++;
            }
        });

        return Ok(Describe(run, lines));
    }

    [HttpGet("loading/eager")]
    public async Task<ActionResult<object>> EagerLoading(CancellationToken cancellationToken)
    {
        await bench.WarmupAsync(cancellationToken);

        var lines = 0;
        var run = await bench.RunAsync(async () =>
        {
            var products = await context.Products
                .Include(p => p.Category)
                .Include(p => p.Seller)
                .Include(p => p.Reviews)
                .Take(200)
                .ToListAsync(cancellationToken);

            foreach (var p in products)
            {
                Console.WriteLine($"{p.Name} - {p.Category?.Name} - {p.Seller?.CompanyName} - {p.Reviews.Count} avis");
                lines++;
            }
        });

        return Ok(Describe(run, lines));
    }

    [HttpGet("loading/explicit")]
    public async Task<ActionResult<object>> ExplicitLoading(CancellationToken cancellationToken)
    {
        await bench.WarmupAsync(cancellationToken);

        var run = await bench.RunAsync(() =>
        {
            var product = context.Products.First();
            context.Entry(product).Reference(p => p.Category).Load();
            context.Entry(product).Reference(p => p.Seller).Load();
            context.Entry(product).Collection(p => p.Reviews).Load();
            Console.WriteLine($"{product.Name} - {product.Category?.Name} - {product.Seller?.CompanyName} - {product.Reviews.Count} avis");
            return Task.CompletedTask;
        });

        return Ok(Describe(run, 1));
    }

    // Variante plus juste pour le tableau de synthèse : explicit loading sur les 200 produits.
    [HttpGet("loading/explicit-200")]
    public async Task<ActionResult<object>> ExplicitLoading200(CancellationToken cancellationToken)
    {
        await bench.WarmupAsync(cancellationToken);

        var lines = 0;
        var run = await bench.RunAsync(async () =>
        {
            var products = await context.Products.Take(200).ToListAsync(cancellationToken);
            foreach (var p in products)
            {
                await context.Entry(p).Reference(x => x.Category).LoadAsync(cancellationToken);
                await context.Entry(p).Reference(x => x.Seller).LoadAsync(cancellationToken);
                await context.Entry(p).Collection(x => x.Reviews).LoadAsync(cancellationToken);
                lines++;
            }
        });

        return Ok(Describe(run, lines));
    }

    [HttpGet("loading/projection")]
    public async Task<ActionResult<object>> Projection(CancellationToken cancellationToken)
    {
        await bench.WarmupAsync(cancellationToken);

        var lines = 0;
        var run = await bench.RunAsync(() =>
        {
            var dtos = context.Products
                .Select(p => new
                {
                    Id = p.Id,
                    Name = p.Name,
                    SellerName = p.Seller!.CompanyName,
                    CategoryName = p.Category!.Name,
                    ReviewCount = p.Reviews.Count,
                    AverageRating = p.Reviews.Average(r => (double?)r.Rating),
                })
                .Take(200)
                .ToList();

            foreach (var p in dtos)
            {
                Console.WriteLine($"{p.Name} - {p.CategoryName} - {p.SellerName} - {p.ReviewCount} avis - {p.AverageRating}");
                lines++;
            }

            return Task.CompletedTask;
        });

        return Ok(Describe(run, lines));
    }

    // ---------------------------------------------------------------------
    // Partie 8 : explosion cartésienne
    // ---------------------------------------------------------------------

    [HttpGet("cartesian/{mode}")]
    public async Task<ActionResult<object>> Cartesian(string mode, CancellationToken cancellationToken)
    {
        await bench.WarmupAsync(cancellationToken);

        var orders = 0;
        var run = await bench.RunAsync(async () =>
        {
            var query = context.Orders.Take(10000)
                .Include(p => p.Lines)
                .ThenInclude(l => l.Product)
                    .ThenInclude(l => l!.Reviews);

            var products = mode == "split"
                ? await query.AsSplitQuery().ToListAsync(cancellationToken)
                : await query.ToListAsync(cancellationToken);

            orders = products.Count;
        });

        return Ok(Describe(run, orders));
    }

    // ---------------------------------------------------------------------
    // Partie 9 : AsNoTracking
    // ---------------------------------------------------------------------

    [HttpGet("tracking")]
    public async Task<ActionResult<object>> Tracking(CancellationToken cancellationToken)
    {
        await bench.WarmupAsync(cancellationToken);

        int trackedCount = 0, noTrackingCount = 0, trackedEntries = 0, noTrackingEntries = 0;

        var tracked = await bench.RunAsync(async () =>
        {
            var list = await context.Products.Take(50_000).ToListAsync(cancellationToken);
            trackedCount = list.Count;
            trackedEntries = context.ChangeTracker.Entries().Count();
        });

        var noTracking = await bench.RunAsync(async () =>
        {
            var list = await context.Products.AsNoTracking().Take(50_000).ToListAsync(cancellationToken);
            noTrackingCount = list.Count;
            noTrackingEntries = context.ChangeTracker.Entries().Count();
        });

        return Ok(new
        {
            tracked = new { result = Describe(tracked, trackedCount), trackedEntries },
            noTracking = new { result = Describe(noTracking, noTrackingCount), trackedEntries = noTrackingEntries },
        });
    }

    // Q19 : modification d'une entité non suivie puis SaveChanges
    [HttpPost("tracking/save")]
    public async Task<ActionResult<object>> NoTrackingSave(CancellationToken cancellationToken)
    {
        var product = await context.Products.AsNoTracking().OrderBy(p => p.Id).FirstAsync(cancellationToken);
        var before = product.Stock;
        product.Stock = before + 1;

        var written = await context.SaveChangesAsync(cancellationToken);
        var inDatabase = await context.Products.AsNoTracking()
            .Where(p => p.Id == product.Id)
            .Select(p => p.Stock)
            .SingleAsync(cancellationToken);

        return Ok(new { product.Id, before, inMemory = product.Stock, written, inDatabase });
    }

    // Q20 : lazy loading sur des entités chargées en AsNoTracking
    [HttpGet("tracking/lazy")]
    public async Task<ActionResult<object>> NoTrackingLazy(CancellationToken cancellationToken)
    {
        await bench.WarmupAsync(cancellationToken);

        try
        {
            var lines = 0;
            var distinctCategoryInstances = 0;
            var run = await bench.RunAsync(async () =>
            {
                var products = await context.Products.AsNoTracking().Take(200).ToListAsync(cancellationToken);
                foreach (var p in products)
                {
                    Console.WriteLine($"{p.Name} - {p.Category?.Name} - {p.Seller?.CompanyName} - {p.Reviews.Count} avis");
                    lines++;
                }

                distinctCategoryInstances = products
                    .Select(p => p.Category)
                    .Distinct(ReferenceEqualityComparer.Instance)
                    .Count();
            });

            return Ok(new { result = Describe(run, lines), distinctCategoryInstances, proxy = "ok" });
        }
        catch (InvalidOperationException exception)
        {
            return Ok(new { error = exception.GetType().Name, exception.Message });
        }
    }

    // ---------------------------------------------------------------------
    // Partie 10 : pagination
    // ---------------------------------------------------------------------

    [HttpGet("pagination")]
    public async Task<ActionResult<object>> Pagination([FromQuery] int page, CancellationToken cancellationToken)
    {
        await bench.WarmupAsync(cancellationToken);

        int badCount = 0, goodCount = 0;

        var bad = await bench.RunAsync(async () =>
        {
            var pageBad = (await context.Products.ToListAsync(cancellationToken))
                .Skip(20 * page).Take(20).ToList();
            badCount = pageBad.Count;
        });

        var good = await bench.RunAsync(async () =>
        {
            var pageGood = await context.Products
                .OrderBy(p => p.Id)
                .Skip(20 * page).Take(20)
                .ToListAsync(cancellationToken);
            goodCount = pageGood.Count;
        });

        return Ok(new { pageBad = Describe(bad, badCount), pageGood = Describe(good, goodCount) });
    }

    // ---------------------------------------------------------------------
    // Partie 12 (bonus) : filtrage indexé, ExecuteUpdate, TagWith
    // ---------------------------------------------------------------------

    [HttpGet("bonus/filter")]
    public async Task<ActionResult<object>> IndexedFilter(
        [FromQuery] decimal minPrice = 1500,
        [FromQuery] int? categoryId = 3,
        CancellationToken cancellationToken = default)
    {
        await bench.WarmupAsync(cancellationToken);

        var count = 0;
        var run = await bench.RunAsync(async () =>
        {
            var query = context.Products
                .AsNoTracking()
                .TagWith("TP3 - filtre prix + catégorie")
                .Where(p => p.Price > minPrice);

            if (categoryId is not null)
            {
                query = query.Where(p => p.CategoryId == categoryId);
            }

            var products = await query.ToListAsync(cancellationToken);
            count = products.Count;
        });

        return Ok(Describe(run, count));
    }

    [HttpPost("bonus/discount/{mode}")]
    public async Task<ActionResult<object>> Discount(string mode, CancellationToken cancellationToken)
    {
        await bench.WarmupAsync(cancellationToken);

        var updated = 0;
        var run = mode == "execute-update"
            ? await bench.RunAsync(async () =>
            {
                updated = await context.Products
                    .TagWith("TP3 - remise 10% ExecuteUpdate")
                    .Where(p => p.CategoryId == 3)
                    .ExecuteUpdateAsync(s => s.SetProperty(p => p.Price, p => p.Price * 0.9m), cancellationToken);
            })
            : await bench.RunAsync(async () =>
            {
                var products = await context.Products
                    .TagWith("TP3 - remise 10% boucle")
                    .Where(p => p.CategoryId == 3)
                    .ToListAsync(cancellationToken);

                foreach (var p in products)
                {
                    p.Price = Math.Round(p.Price * 0.9m, 2);
                }

                updated = await context.SaveChangesAsync(cancellationToken);
            });

        return Ok(Describe(run, updated));
    }

    // ---------------------------------------------------------------------

    private static LabResult Describe(LabRun run, int rows) =>
        new(run.ElapsedMs, run.SqlQueryCount, run.ColumnsFetched, Math.Round(run.AllocatedMo, 2), rows,
            run.SqlStatements.Take(3).Select(Shorten).ToList());

    private static string Shorten(string sql) =>
        sql.Length <= 1500 ? sql : sql[..1500] + " ...";

    private sealed record LabResult(
        long ElapsedMs,
        int SqlQueryCount,
        int? ColumnsFetched,
        double AllocatedMo,
        int Rows,
        IReadOnlyList<string> Sql);
}
