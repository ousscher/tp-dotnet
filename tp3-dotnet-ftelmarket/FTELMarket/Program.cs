using FTELMarket.Infrastructure;
using FTELMarket.Performance;
using Microsoft.EntityFrameworkCore;

const string FrontCorsPolicy = "FtelMarketFront";

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddScoped<SqlQueryCounter>();

builder.Services.AddScoped<QueryCounterInterceptor>();

builder.Services.AddDbContext<FtelMarketDbContext>(
    (serviceProvider, options) =>
    {
        options
            // Partie 7 : proxies de lazy loading (navigations virtual dans les entités).
            .UseLazyLoadingProxies()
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

builder.Services.AddControllers();
builder.Services.AddOpenApi();

// Le front tourne sur une autre origine : le navigateur bloque ses appels sans cette autorisation.
builder.Services.AddCors(options =>
    options.AddPolicy(FrontCorsPolicy, policy => policy
        .WithOrigins(builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [])
        .AllowAnyHeader()
        .AllowAnyMethod()));

var app = builder.Build();

// Applique les migrations en attente puis remplit la base si elle est vide (~860 000 lignes).
using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<FtelMarketDbContext>();
    await context.Database.MigrateAsync();
    await new DataSeeder(context).SeedAsync();
}

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}
else
{
    app.UseHttpsRedirection();
}

app.UseCors(FrontCorsPolicy);

app.MapControllers();

app.Run();
