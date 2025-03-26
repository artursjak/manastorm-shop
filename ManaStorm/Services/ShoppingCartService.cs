using System.Text.Json;
using Microsoft.JSInterop;
using ManaStorm.Models;

namespace ManaStorm.Services;

public class ShoppingCartService
{
    private readonly IJSRuntime _jsRuntime;
    private const string StorageKey = "manastorm_cart";

    public event Action? OnCartChanged;

    public ShoppingCartService(IJSRuntime jsRuntime)
    {
        _jsRuntime = jsRuntime;
    }

    public class CartItem
    {
        public Card Card { get; set; } = new Card();
        public int Quantity { get; set; }
    }

    public async Task<List<CartItem>> GetCartItems()
    {
        try
        {
            var json = await _jsRuntime.InvokeAsync<string>("localStorage.getItem", StorageKey);

            if (string.IsNullOrEmpty(json))
                return new List<CartItem>();

            return JsonSerializer.Deserialize<List<CartItem>>(json) ?? new List<CartItem>();
        }
        catch
        {
            return new List<CartItem>();
        }
    }
public async Task AddToCart(Card card, int quantity = 1)
    {
        var items = await GetCartItems();

        var existingItem = items.FirstOrDefault(i => i.Card.Id == card.Id);

        if (existingItem != null)
        {
            existingItem.Quantity += quantity;
        }
        else
        {
            items.Add(new CartItem
            {
                Card = card,
                Quantity = quantity
            });
        }

        await SaveCart(items);
        NotifyCartChanged();
    }

    public async Task UpdateQuantity(int cardId, int quantity)
    {
        if (quantity <= 0)
        {
            await RemoveFromCart(cardId);
            return;
        }

        var items = await GetCartItems();
        var item = items.FirstOrDefault(i => i.Card.Id == cardId);

        if (item != null)
        {
            item.Quantity = quantity;
            await SaveCart(items);
            NotifyCartChanged();
        }
    }

    public async Task RemoveFromCart(int cardId)
    {
        var items = await GetCartItems();
        var item = items.FirstOrDefault(i => i.Card.Id == cardId);

        if (item != null)
        {
            items.Remove(item);
            await SaveCart(items);
            NotifyCartChanged();
        }
    }

    public async Task ClearCart()
    {
        await _jsRuntime.InvokeVoidAsync("localStorage.removeItem", StorageKey);
        NotifyCartChanged();
    }

    public async Task<int> GetCartItemCount()
    {
        var items = await GetCartItems();
        return items.Sum(i => i.Quantity);
    }
    private async Task SaveCart(List<CartItem> items)
    {
        var options = new JsonSerializerOptions
        {
            WriteIndented = true,
            PropertyNameCaseInsensitive = true
        };
        
        var json = JsonSerializer.Serialize(items, options);
        await _jsRuntime.InvokeVoidAsync("localStorage.setItem", StorageKey, json);
    }

    private void NotifyCartChanged() => OnCartChanged?.Invoke();
}

    