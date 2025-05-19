using ManaStorm.Components;
using ManaStorm.Data;
using ManaStorm.Services;
using Microsoft.EntityFrameworkCore;
using ManaStorm.Services;
using Microsoft.AspNetCore.Components.Authorization;
using Blazored.LocalStorage;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using ILocalStorageService = ManaStorm.Services.ILocalStorageService;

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

// Register application services
builder.Services.AddScoped<ICardService, CardService>();

// Authentication and storage services
builder.Services.AddBlazoredLocalStorage();
builder.Services.AddScoped<ILocalStorageService, LocalStorageService>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<AuthenticationStateProvider, CustomAuthStateProvider>();

// Add authentication and authorization services
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/login";
        options.AccessDeniedPath = "/login";
    });

// Other application services
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ShoppingCartService>();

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
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseAntiforgery();

// Add authentication middleware to the pipeline
app.UseAuthentication();
app.UseAuthorization();

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

// Database test code
using (var scope = app.Services.CreateScope()){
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
