using Mana_Storm.Components;
using ManaStorm.Data;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// 1. Read the connection string
string connectionString = builder.Configuration.GetConnectionString("DefaultConnection");

// 2. Register the DbContext
builder.Services.AddDbContext<MyDbContext>(options =>
    options.UseNpgsql(connectionString)
);

builder.Services.AddScoped<ManaStorm.Services.ICardService, ManaStorm.Services.CardService>();

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

var app = builder.Build();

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
        
        // Test connection
        bool canConnect = dbContext.Database.CanConnect();
        Console.WriteLine($"Connection to database: {(canConnect ? "Successful" : "Failed")}");

        if (canConnect)
        {
            // Try to read formats
            var formats = dbContext.Formats.ToList();
            Console.WriteLine($"Retrieved {formats.Count} formats from database:");
            foreach (var format in formats)
            {
                Console.WriteLine($"- ID: {format.Id}, Name: {format.Name}");
            }

            // Try to count cards (if any)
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