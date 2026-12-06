# TP 3 — Entity Framework Core & Performances

Ce troisième TP a pour but de vous faire manipuler Entity Framework.
Il vous est demandé de rendre un court compte rendu au format texte, répondant au 21 questions du sujet. Le rendu se fait sur universitice et est ouvert jusqu'au 11/12/2026 à 12h30.
Bon TP !

## 1. Définition du domaine métier

La marketplace met en relation des **vendeurs** qui publient des **produits** classés par **catégorie**. Les **clients** passent des **commandes** composées de **lignes de commande**, et laissent des **avis** sur les produits.

```
Category (1) ──────< (N) Product
Seller   (1) ──────< (N) Product
Product  (1) ──────< (N) Review
Product  (1) ──────< (N) OrderLine
Order    (1) ──────< (N) OrderLine
Customer (1) ──────< (N) Order
```

C'est ce modèle relationnel qui va servir de terrain de jeu pour observer les comportements de l'ORM.

---

## 2. — Rappels paramétrage de Entity Framework

### 2.1 Paquets NuGet

Ajoutez à votre projet API les paquets suivants s'ils ne le sont pas déjà (version 10.x) :

```bash
dotnet add package Npgsql.EntityFrameworkCore.PostgreSQL
dotnet add package Microsoft.EntityFrameworkCore.Design
dotnet add package Microsoft.EntityFrameworkCore.Proxies   # pour le lazy loading (7.)
dotnet add package Bogus                                    # génération de fausses données
dotnet add package EFCore.BulkExtensions.PostgreSql        # insertion en masse (COPY)
```

Installez l'outil CLI de migrations s'il ne l'est pas déjà :

```bash
dotnet tool install --global dotnet-ef
```

### 2.2 Chaîne de connexion (PostgreSQL)

Dans `appsettings.Development.json` :

```json
{
  "ConnectionStrings": {
    "FtelMarket": "Host=localhost;Port=5432;Database=ftelmarket;Username=postgres;Password=postgres"
  }
}
```

> 💡 Une instance PostgreSQL est nécessaire : Docker, installation locale ou serveur distant, c'est votre choix. Le `docker-compose.yml` de l'API en démarre une en une commande : `docker compose up -d`.

---

## 3. — Le modèle de données & le DbContext

### 3.1 Rappels sur le DbContext

DbContext est la classe centrale d'Entity Framework.
Elle permet de configurer le modèle de données de l'application puis d'interragir avec la base de données.

Pour enregistrer une nouvelle table en base de données, il faut définir des propriétés de type `DbSet<Entity>`. Le nom de la propriéré sera, par défaut, le nom de la table corrsepondante qui sera créée.
Via une méthode `OnModelCreating`, il est également possible de configurer plus en profondeur les différentes tables et leurs relations (contraintes, indexs, etc.)

Voici le DbContext à créer dans le cadre du projet de MarketPlace :

```csharp
public class FtelMarketDbContext(DbContextOptions<FtelMarketDbContext> options) : DbContext(options)
{
    public DbSet<Product> Products => Set<Product>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderLine> OrderLines => Set<OrderLine>();
    public DbSet<Seller> Sellers => Set<Seller>();
    public DbSet<Review> Reviews => Set<Review>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // 🔧 À COMPLÉTER au cours du TP.
    }
}
```

Complétez et créez les classes manquantes du modèle de données.

### 3.2 Code réponse

Créez (ou adaptez) les entités suivantes. Les propriétés de navigation matérialisent les relations.

Les entités `Product`, `Category`, `Customer`, `Order` et `OrderLine` existent déjà (TP 1 et 2) : on les **complète** sans rien renommer, et on crée `Seller` et `Review`. Les propriétés marquées `// TP 3` sont celles à ajouter.

```csharp
public class Category
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public ICollection<Product> Products { get; set; } = new List<Product>();
}

public class Seller                                     // TP 3
{
    public int Id { get; set; }
    public string CompanyName { get; set; } = string.Empty;
    public string Country { get; set; } = string.Empty;
    public ICollection<Product> Products { get; set; } = new List<Product>();
}

public class Product
{
    public int Id { get; set; }
    public Guid? ExternalId { get; set; }
    public string? Reference { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public decimal Price { get; set; }
    public int Stock { get; set; }

    public int CategoryId { get; set; }
    public Category? Category { get; set; }

    public int? SellerId { get; set; }      // TP 3
    public Seller? Seller { get; set; }     // TP 3

    public ICollection<Review> Reviews { get; set; } = new List<Review>();          // TP 3
    public ICollection<OrderLine> OrderLines { get; set; } = new List<OrderLine>(); // TP 3

    public DateTime CreatedAt { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
}

public class Review     // TP 3
{
    public int Id { get; set; }
    public int Rating { get; set; } // 1 à 5
    public string Comment { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }

    public int ProductId { get; set; }
    public Product? Product { get; set; }
}

public class Customer
{
    public Guid Id { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public DateTimeOffset UpdatedAt { get; set; }
    public ICollection<Order> Orders { get; set; } = new List<Order>();
}

public class Order
{
    public Guid Id { get; set; }
    public string OrderNumber { get; set; } = string.Empty;
    public Guid CustomerId { get; set; }
    public Customer? Customer { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTimeOffset UpdatedAt { get; set; }
    public ICollection<OrderLine> Lines { get; set; } = new List<OrderLine>();
}

public class OrderLine
{
    public int Id { get; set; }
    public Guid OrderId { get; set; }
    public Order? Order { get; set; }
    public Guid ProductExternalId { get; set; }

    public int? ProductId { get; set; }     // TP 2
    public Product? Product { get; set; }   // TP 2

    public string ProductReference { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
}
```

### 3.3 Enregistrement dans le conteneur DI

Dans `Program.cs` :

```csharp
builder.Services.AddDbContext<FtelMarketDbContext>(options =>
    options.UseNpgsql(
        builder.Configuration.GetConnectionString("FtelMarket")));
```

### 3.4 Migration

Lancez la commande suivante dans le réperoire de votre projet (.csproj) pour générer la migration qui ajoute les nouvelles tables et colonnes :

```bash
dotnet ef migrations add AddPerformanceModel
```

Prenez le temps de regarder le format des fichiers générés dans le répertoire Migrations.

Pour exécuter cette migration en BDD, exécutez ensuite cette commande :

```bash
dotnet ef database update
```

> Ouvrez la base avec l'outil de votre choix (pgAdmin, DBeaver, l'explorateur de bases de Rider ou de VS Code). Vérifiez que les 7 tables existent, avec les clés étrangères attendues.

Aucune configuration manuelle n'a été déclarée dans le DbContext. Entity Framework a donc utilisé ses paramètres par défaut pour définir les différentes entités.

Ajoutez différentes instructions pour configurer votre modèle de données :

- Définissez une propriété calculée `FullName` dans `Customer`, composée du nom et prénom du client ;
- Définissez une règle d'unicité sur le nom des catégories ;
- Utilisez les instructions `.HasOne`, `.HasMany`, `.WithOne`, `.WithMany`, `.HasForeignKey`, `.UsingEntity` pour définir explicitement les différentes relations de votre modèle de données.
  > Ici comme le modèle de données est simple, Entity Framework devinait implicitement les différentes relations. La déclaration explicite peut être utile dans des cas plus complexes.

## 4. — Générer un volume de données réaliste et l'instrumenter

**🎯 Objectif :** Peupler la base de données avec des données réalistes et se doter d'outils de mesure.

### 4.1 Injecter des classes de monitoring

Ajoutez les 2 packages nuget suivants : Bogus et EFCore.BulkExtensions.

> ❓ Q1 À quoi servent ces deux packages ?

Ajoutez dans votre projet les classes `SqlQueryCounter`, `QueryCounterInterceptor`, `LabBench` et `DataSeeder`. (disponibles dans le zip du TP)

> ❓ Q2 Expliquez brièvement l'utilité de ces quatre classes.

Complétez la configuration du `DbContext` avec le code suivant à ajouter en haut du Program.Cs (remplacez la configuration du DBContexte faite dans les TP précédents par la nouvelle) :

```csharp
builder.Services.AddScoped<SqlQueryCounter>();

builder.Services.AddScoped<QueryCounterInterceptor>();

builder.Services.AddDbContext<FtelMarketDbContext>(
    (serviceProvider, options) =>
    {
        options
            .UseNpgsql(builder.Configuration.GetConnectionString("FtelMarket"))
            .AddInterceptors(serviceProvider.GetRequiredService<QueryCounterInterceptor>());

        if (builder.Environment.IsDevelopment())
        {
            options
                .LogTo(
                    Console.WriteLine,
                    [DbLoggerCategory.Database.Command.Name],
                    LogLevel.Information
                )
                // Affiche la valeur des parametres SQL : indispensable en TP,
                // interdit en production (fuite de donnees personnelles).
                .EnableSensitiveDataLogging();
        }
    }
);

builder.Services.AddScoped<DataSeeder>();
builder.Services.AddScoped<LabBench>();
```

Dans `Program.cs`, après `builder.Build()` ajoutez également ces instructions :

```csharp
using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<FtelMarketDbContext>();
    await context.Database.MigrateAsync();
    await new DataSeeder(context).SeedAsync();
}
```

> ❓ Q3 Etudiez et expliquez brièvement chacunes des instructions copiées/collées

### 4.2 Un endpoint « laboratoire »

Créez un contrôleur `LabController` dédié aux expériences de ce TP. Chaque section ci-dessous correspondra à un ou plusieurs endpoints que vous comparerez.

> Un appel à un endpoint simple affiche dans la console le `SELECT` généré et le temps d'exécution.  
> Utilisez la classe `LabBench` (par injection de dépendance) pour récupérer automatiquement les mesures d'une requête. Exemple d'utilisation :
>
> ```csharp
> await bench.WarmupAsync(cancellationToken);
> var example = await bench.RunAsync(
>    async () =>
>    {
>        var products = await context.Products
>            .ToListAsync(cancellationToken);
>
>        var productsIds = products.Select(p => p.Id);
>
>        return productsIds.Count();
>    });
> ```

---

## 5. — Insertions SQL

**🎯 Objectif :** Comparer différentes stratégies d'insertion de données dans la base SQL.

Comparez quatre stratégies d'insertion sur **20 000 lignes** (d'une nouvelle entité simple que vous créez pour l'exercice, pensez à vider la BDD entre chaque test !) :

- (a) `AddAsync` + `SaveChangesAsync` **dans une boucle** (limitez cette insertion à 1000 lignes),
- (b) `AddAsync` **dans une boucle** + un seul `SaveChangesAsync` en sortie de la boucle,
- (b) `AddRangeAsync` + un seul `SaveChangesAsync`,
- (c) `BulkInsertAsync` + un seul `SaveChangesAsync`.

> ❓ Répondez aux deux questions suivantes :
> - Q4  Chronométrez les quatre stratégies. Quel écart observez-vous ?
> - Q5  Renseignez-vous et expliquez pourquoi `BulkInsertAsync` est beaucoup plus rapide ?

---

## 6. — `IEnumerable` vs `IQueryable` : où s'exécute le filtre ?

**🎯 Objectif :** la démonstration centrale du TP. **Le type de votre variable décide de l'endroit où le travail est fait** — dans PostgreSQL ou dans votre processus .NET.

### 6.1 Liste vs Queryable

Comparez ces deux versions d'une même recherche « produits à plus de 1500 € » :

```csharp
IEnumerable<Product> productsA = await context.Products.ToListAsync(cancellationToken);
var expensiveA = productsA.Where(p => p.Price > 1500).ToList();

IQueryable<Product> productsB = context.Products;
var expensiveB = await productsB.Where(p => p.Price > 1500).ToListAsync(cancellationToken);
```

Instrumentez les deux avec `Bench` et observez le **SQL généré** dans la console.

> ❓ Q6 Quelle est la différence entre les deux requêtes ?

### 6.2 Enumerable vs Queryable

Testez et expliquez :

```csharp
// Le Where est-il traduit en SQL ? Et le Count() de fin ?
var count = context.Products
    .Where(p => p.Price > 1500)
    .AsEnumerable()
    .Count(p => p.Stock > 0);
```

Réécrivez la requête ci-dessus pour que **les deux** filtres soient exécutés côté base. Comparez le SQL et le temps.

> ❓ Q7 Quelle est la différence entre une requête Enumerable et une requête Queryable ?

### 6.3 ToList vs Enumerable

Définissez la méthode ci-dessous :

```csharp
public IEnumerable<Product> GetAllWithStock() {
    return context.Products
        .Where(p => p.Stock > 0);
}
```

Testez les deux appels suivants :

```csharp
var test1 = GetAllWithStock();

var test2 = GetAllWithStock().ToList();
```

Que se passe-t-il sur chaque ligne ?

Ecrivez deux nouvelles requêtes de test.

```csharp
    var test3 = context.Products.AsEnumerable()
        .Where(p => p.Stock > 0)
        .ToList();

    var test4 = context.Products.ToList()
        .Where(p => p.Stock > 0)
        .ToList();
}
```

> ❓ Q8 Quelle est la différence entre ces deux instructions ?

### 6.4 Opérations possibles en Queryable

1. Définissez une méthode C# `EstEnPromo(Product p)` qui retourne true si le stock du produit est < 10. Ecrivez ensuite la requête `await context.Products.Where(p => EstEnPromo(p)).ToListAsync(cancellationToken)`

   > ❓ Q9 Que se passe-t-il à l'exécution ? Pourquoi ?

2. Définissez la même méthode C# `EstEnPromo` mais en tant que propriété calculée dans l'entité Product (`public bool EstEnPromo => ...`). Ecrivez ensuite la requête `await context.Products.Where(p => p.EstEnPromo).ToListAsync(cancellationToken)`

   > ❓ Q10 Que se passe-t-il à l'exécution ? Pourquoi ?

---

## 7. — Charger les relations : eager, lazy, explicit, projection

**🎯 Objectif :** afficher les produits **avec** leur catégorie, leur vendeur et leurs avis, et comparer les stratégies de chargement.

### 7.1 Le problème N+1 (lazy loading)

Activez d'abord le **lazy loading** dans Program.cs :

```csharp
options.UseLazyLoadingProxies()
       .UseNpgsql(connectionString);
```

> Le lazy loading exige que les propriétés de navigation soient `virtual`. Rendez `Category`, `Seller`, `Reviews`, etc. `virtual` dans vos entités.

Puis exécutez ce code sur les 200 premiers produits :

```csharp
var products = await context.Products.Take(200).ToListAsync(cancellationToken);
foreach (var p in products)
{
    Console.WriteLine($"{p.Name} - {p.Category?.Name} - {p.Seller?.CompanyName} - {p.Reviews.Count} avis");
}
```

> ❓ Q11 Comptez les requêtes générées et observez-les dans la console. Que remarquez-vous et quel est le problème ?

### 7.2 Eager loading avec `Include`

```csharp
var products = await context.Products
    .Include(p => p.Category)
    .Include(p => p.Seller)
    .Include(p => p.Reviews)
    .Take(200)
    .ToListAsync(cancellationToken);

foreach (var p in products)
{
    Console.WriteLine($"{p.Name} - {p.Category?.Name} - {p.Seller?.CompanyName} - {p.Reviews.Count} avis");
}
```

> ❓ Q12 Combien de requêtes SQL maintenant ? Observez et commentez la requête SQL ainsi générée.

### 7.3 Explicit loading

Chargez une relation à la demande :

```csharp
var product = context.Products.First();
context.Entry(product).Reference(p => p.Category).Load();
context.Entry(product).Reference(p => p.Seller).Load();
context.Entry(product).Collection(p => p.Reviews).Load();
```

> ❓ Q13 Quelles requêtes SQL sont générées ?

### 7.4 Projection : ne charger que ce dont on a besoin

Souvent, on n'a pas besoin de l'entité complète. Projeter dans un DTO réduit drastiquement les données transférées :

```csharp
var dtos = context.Products
    .Select(p => new
    {
        Id = p.Id,
        Name = p.Name,
        SellerName = p.Seller.CompanyName,
        CategoryName = p.Category.Name,
        ReviewCount = p.Reviews.Count,
        AverageRating = p.Reviews.Average(r => (double?)r.Rating)
    })
    .Take(200)
    .ToList();

foreach (var p in dtos)
{
    Console.WriteLine($"{p.Name} - {p.CategoryName} - {p.SellerName} - {p.ReviewCount} avis - {p.AverageRating}");
}
```

Comparez la taille du SQL et le temps avec la version `Include`.

> ❓ Q14 Quelle est la différence entre les 2 requêtes SQL générées et pourquoi cette solution est plus efficace ?

### 7.5 Tableau de synthèse à remplir

> ❓ Q15 Remplissez le tableau de synthèse ci-dessous

| Stratégie           | Nb requêtes SQL | Temps (ms) | Colonnes rapatriées |
| ------------------- | --------------- | ---------- | ------------------- |
| Lazy loading        |                 |            |                     |
| Eager `Include`     |                 |            |                     |
| Explicit loading    |                 |            |                     |
| Projection `Select` |                 |            |                     |

---

## 8. — Explosion cartésienne & `AsSplitQuery`

**🎯 Objectif :** comprendre pourquoi charger **plusieurs collections** avec `Include` peut faire exploser le volume de lignes, et comment y remédier.

### 8.1 Reproduire l'explosion

```csharp
var products = await context.Orders.Take(10000)
    .Include(p => p.Lines)
    .ThenInclude(l => l.Product)
        .ThenInclude(l => l!.Reviews)
    .ToListAsync(cancellationToken);
```

La durée d'exécution des requêtes SQL est affichée dans la console, entre parenthèses après `Executed DbCommand`.
Observez dans les logs la taille du jeu de résultats.

### 8.2 Corriger avec `AsSplitQuery`

```csharp
var products = await context.Orders.Take(10000)
    .Include(p => p.Lines)
    .ThenInclude(l => l.Product)
        .ThenInclude(l => l!.Reviews)
    .AsSplitQuery()
    .ToListAsync(cancellationToken);
```

> ❓ Répondez aux deux questions suivantes :
> - Q16 Combien de requêtes SQL génère la version _single query_ ? La version _split_ ? Comparez le nombre de lignes transférées et le temps.
> - Q17 Quel est le **compromis** du split query ?

---

## 9. — Suivi des entités : `AsNoTracking`

**🎯 Objectif :** montrer le coût du _change tracker_ sur des requêtes en lecture seule.

Par défaut, chaque entité renvoyée par une requête est **suivie** (EF garde un instantané pour détecter les modifications). Pour une API en lecture seule (`GET`), c'est du travail inutile.

```csharp
// Suivi (défaut)
var tracked = await context.Products.Take(50_000).ToListAsync(cancellationToken);

// Sans suivi
var noTracking = await context.Products.AsNoTracking().Take(50_000).ToListAsync(cancellationToken);
```

Chronométrez et mesurez aussi la **mémoire** (attribut AllocatedMo du résultat du LabBench)

> ❓ Répondez aux deux questions suivantes :
> - Q18 Quel écart de temps / mémoire observez-vous sur 50 000 entités ?
> - Q19 Que risque-t-on si on fait `AsNoTracking()` puis qu'on tente `SaveChanges()` sur une entité modifiée ?
> - Q20 Que se passe-t-il si on fait `AsNoTracking()` puis qu'on tente de charger une relation N+1 en LazyLoading ?

---

## 10. — Pagination correcte (et le piège de la pagination en mémoire)

**🎯 Objectif :** ne jamais rapatrier 100 000 lignes pour n'en afficher que 20.

Comparez :

```csharp
var page = 0;

var pageBad = (await context.Products.ToListAsync(cancellationToken))
    .Skip(20 * page).Take(20).ToList();

var pageGood = await context.Products
    .OrderBy(p => p.Id)
    .Skip(20 * page).Take(20)
    .ToListAsync(cancellationToken);
```

> ❓ Q21 Quelles sont les différences entre les deux expressions ?

---

## 11. Exercice de synthèse — L'écran « Catalogue haute volumétrie » (bonus)

**🎯 Objectif :** rassembler toutes les notions des parties précédentes dans un écran de listing sur 100 000 produits, servi par **un seul endpoint**.

Développez un endpoint `GET /api/catalog/products` qui renvoie **une page** du catalogue, avec :

| Capacité          | Détail attendu                                                                        |
| ----------------- | ------------------------------------------------------------------------------------- |
| Pagination        | `page`, `pageSize` (borné à 100), `LIMIT`/`OFFSET` **en base**                        |
| Recherche         | `search` sur le nom et la description, insensible à la casse                          |
| Filtres           | `categoryId`, `sellerId`, `minPrice`, `maxPrice`, `inStockOnly`, `minRating`          |
| Tri               | `sortBy` (nom, prix, stock, date, note, nombre d'avis) + `sortDescending`             |
| Données par ligne | produit, catégorie, vendeur, **note moyenne**, **nombre d'avis**, **quantité vendue** |
| Mesures           | temps, nombre de requêtes SQL, lignes rapatriées, entités suivies, mémoire            |

**Optimisez au maximum la mémoire et la vitesse d'exécution de la requête, pour toutes les configurations de filtres et de tris !**

## 12. Aller plus loin (bonus)

À traiter si vous avez terminé et validé les parties précédentes.

- **Index** : ajoutez un index sur `Product.Price` et `Product.CategoryId` dans `OnModelCreating`
  (`modelBuilder.Entity<Product>().HasIndex(p => p.Price);`), régénérez une migration, et remesurez la requête de filtrage.
- **`ExecuteUpdate` / `ExecuteDelete`** : appliquez une remise de 10 % à tous les produits d'une catégorie **sans les charger en mémoire** :
  ```csharp
  await context.Products
      .Where(p => p.CategoryId == 3)
      .ExecuteUpdateAsync(s => s.SetProperty(p => p.Price, p => p.Price * 0.9m));
  ```
  Comparez avec l'approche « charger → modifier en boucle → `SaveChanges` ».
- **`TagWith("...")`** pour annoter vos requêtes et les retrouver facilement dans les logs / le profiler SQL.