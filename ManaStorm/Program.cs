using ManaStorm.Components;
using ManaStorm.Data;
using ManaStorm.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

var builder = WebApplication.CreateBuilder(args);

// 1. Read the connection string
string connectionString = builder.Configuration.GetConnectionString("DefaultConnection");

// 2. Register the DbContext
builder.Services.AddDbContext<MyDbContext>(options =>
    options.UseNpgsql(connectionString)
);

builder.Services.AddMemoryCache(); // Enables in-memory caching
builder.Services.AddSingleton<CardCacheService>(); // Register the cache service
builder.Services.AddScoped<ICardService, CardService>();


builder.Services.AddScoped<ManaStorm.Services.ICardService, ManaStorm.Services.CardService>();
builder.Services.AddScoped<ManaStorm.Services.ShoppingCartService>();

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

var app = builder.Build();


// Preload cache at app startup
using (var scope = app.Services.CreateScope())
{
    var cardCacheService = scope.ServiceProvider.GetRequiredService<CardCacheService>();
    await cardCacheService.GetAllCardsAsync(); // Load data into memory
}


// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseStaticFiles();
app.UseAntiforgery();

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    try
    {
        var dbContext = services.GetRequiredService<MyDbContext>();
        Console.WriteLine("Testing database connection...");
        
        bool canConnect = dbContext.Database.CanConnect();
        Console.WriteLine($"Connection to database: {(canConnect ? "Successful" : "Failed")}");

        if (canConnect)
        {
            var formats = dbContext.Formats.ToList();
            Console.WriteLine($"Retrieved {formats.Count} formats from database:");
            foreach (var format in formats)
            {
                Console.WriteLine($"- ID: {format.Id}, Name: {format.Name}");
            }
            
            int cardCount = dbContext.Set<ManaStorm.Models.Card>().Count();
            Console.WriteLine($"Total cards in database: {cardCount}");
        }
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Database test failed with error: {ex.Message}");
    }
}


app.Run();