# TP3 - Entity Framework Core et performances

API FTELMarket du TP1, passée sur PostgreSQL et complétée avec le modèle du TP3
(Seller, Review, Customer, Order, OrderLine).

## Contenu

| Dossier / fichier | Description |
| --- | --- |
| `FTELMarket/` | API ASP.NET Core (.NET 10, EF Core 10, Npgsql) |
| `FTELMarket/Performance/` | Classes fournies : `DataSeeder`, `LabBench`, `SqlQueryCounter`, `QueryCounterInterceptor` |
| `FTELMarket/Controllers/LabController.cs` | Un endpoint par expérience du TP (`/api/lab/...`) |
| `FTELMarket/Controllers/CatalogController.cs` | Bonus partie 11 : `GET /api/catalog/products` |
| `FTELMarket/FTELMarket.http` | Toutes les requêtes du TP prêtes à lancer |
| `rapport/` | Compte rendu (réponses aux 21 questions), source LaTeX + PDF |
| `ennoncé/` | Sujet du TP |

## Lancement

```bash
# PostgreSQL (port 5433 sur l'hôte)
docker compose up -d

cd FTELMarket
dotnet run --launch-profile http
```

Au premier démarrage, les migrations sont appliquées et la base est remplie
par le `DataSeeder` (~860 000 lignes, quelques dizaines de secondes).
L'API écoute sur http://localhost:5082.

Pour remettre la base dans son état initial : `POST /api/lab/reseed`.

## Rapport

```bash
cd rapport
pdflatex rapport.tex && pdflatex rapport.tex
```
