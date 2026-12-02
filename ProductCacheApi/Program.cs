using Microsoft.Extensions.Caching.Memory;

var builder = WebApplication.CreateBuilder(args);

// 1. Rejestracja usługi IMemoryCache w kontenerze DI
builder.Services.AddMemoryCache();

var app = builder.Build();

// 2. Słownik pełniący funkcję źródła danych (bazy danych)
var productsDatabase = new Dictionary<int, Product>
{
    { 1, new Product(1, "Laptop biurowy", 3499.00m) },
    { 2, new Product(2, "Mysz bezprzewodowa", 129.99m) },
    { 3, new Product(3, "Monitor 27 cali", 1199.50m) }
};

// 3. Endpoint GET /products/{id} ze strategią cache-aside
app.MapGet("/products/{id:int}", async (int id, IMemoryCache cache) =>
{
    string cacheKey = $"product:{id}";

    // Próba odczytu z pamięci podręcznej (HIT)
    if (cache.TryGetValue(cacheKey, out Product? cachedProduct) && cachedProduct is not null)
    {
        return Results.Ok(new
        {
            cachedProduct.Id,
            cachedProduct.Name,
            cachedProduct.Price,
            cacheStatus = "HIT"
        });
    }

    // Brak w cache (MISS) -> symulacja opóźnienia odczytu ze źródła danych (500 ms)
    await Task.Delay(500);

    // Pobranie ze słownika
    if (!productsDatabase.TryGetValue(id, out var productFromDb))
    {
        return Results.NotFound(new { message = $"Produkt o ID {id} nie istnieje." });
    }

    // Zapisanie w cache z bezwzględnym czasem wygaśnięcia 60 sekund
    var cacheOptions = new MemoryCacheEntryOptions()
        .SetAbsoluteExpiration(TimeSpan.FromSeconds(60));

    cache.Set(cacheKey, productFromDb, cacheOptions);

    return Results.Ok(new
    {
        productFromDb.Id,
        productFromDb.Name,
        productFromDb.Price,
        cacheStatus = "MISS"
    });
});

app.Run();

// Model danych produktu
record Product(int Id, string Name, decimal Price);