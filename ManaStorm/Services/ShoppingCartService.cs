using System.Text.Json;
using Microsoft.JSInterop;
using ManaStorm.Models;

namespace ManaStorm.Services;

public class ShoppingCartService
{
    private readonly IJSRuntime _jsRuntime;
    private readonly ICardService _cardService;
    private const string StorageKey = "manastorm_cart";

    public event Action? OnCartChanged;

    public ShoppingCartService(IJSRuntime jsRuntime, ICardService cardService)
    {
        _jsRuntime = jsRuntime;
        _cardService = cardService;
    }

    public class CartItem
    {
        public int CardId { get; set; }
        public int Quantity { get; set; }
        public Card? Card { get; set; }
    }

    public async Task<List<CartItem>> GetCartItemsAsync()
    {
        try
        {
            var json = await _jsRuntime.InvokeAsync<string>("localStorage.getItem", StorageKey);

            if (string.IsNullOrEmpty(json))
                return new List<CartItem>();
            
            var storageItems = JsonSerializer.Deserialize<List<IDQuantityPair>>(json) ?? new List<IDQuantityPair>();
            
            var cartItems = new List<CartItem>();
            foreach (var item in storageItems)
            {
                var card = await _cardService.GetCardByIdAsync(item.CardId);
                cartItems.Add(new CartItem 
                { 
                    CardId = item.CardId, 
                    Quantity = item.Quantity, 
                    Card = card 
                });
            }

            return cartItems;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error getting cart items: {ex.Message}");
            return new List<CartItem>();
        }
    }

    public async Task AddToCartAsync(Card card, int quantity = 1)
    {
        try
        {
            var json = await _jsRuntime.InvokeAsync<string>("localStorage.getItem", StorageKey);
            var storageItems = string.IsNullOrEmpty(json) 
                ? new List<IDQuantityPair>() 
                : JsonSerializer.Deserialize<List<IDQuantityPair>>(json) ?? new List<IDQuantityPair>();
            
            var existingItem = storageItems.FirstOrDefault(i => i.CardId == (int)card.Id);
            if (existingItem != null)
            {
                existingItem.Quantity += quantity;
            }
            else
            {
                storageItems.Add(new IDQuantityPair 
                { 
                    CardId = (int)card.Id, 
                    Quantity = quantity 
                });
            }
            
            await _jsRuntime.InvokeVoidAsync(
                "localStorage.setItem", 
                StorageKey, 
                JsonSerializer.Serialize(storageItems)
            );
            
            OnCartChanged?.Invoke();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error adding to cart: {ex.Message}");
        }
    }

    public async Task UpdateQuantityAsync(int cardId, int newQuantity)
    {
        if (newQuantity <= 0)
        {
            await RemoveFromCartAsync(cardId);
            return;
        }

        var json = await _jsRuntime.InvokeAsync<string>("localStorage.getItem", StorageKey);
        if (string.IsNullOrEmpty(json))
            return;

        var storageItems = JsonSerializer.Deserialize<List<IDQuantityPair>>(json) ?? new List<IDQuantityPair>();
        var item = storageItems.FirstOrDefault(i => i.CardId == cardId);
        
        if (item != null)
        {
            item.Quantity = newQuantity;
            await _jsRuntime.InvokeVoidAsync("localStorage.setItem", StorageKey, JsonSerializer.Serialize(storageItems));
            OnCartChanged?.Invoke();
        }
    }

    public async Task RemoveFromCartAsync(int cardId)
    {
        var json = await _jsRuntime.InvokeAsync<string>("localStorage.getItem", StorageKey);
        if (string.IsNullOrEmpty(json))
            return;

        var storageItems = JsonSerializer.Deserialize<List<IDQuantityPair>>(json) ?? new List<IDQuantityPair>();
        var item = storageItems.FirstOrDefault(i => i.CardId == cardId);
        
        if (item != null)
        {
            storageItems.Remove(item);
            await _jsRuntime.InvokeVoidAsync("localStorage.setItem", StorageKey, JsonSerializer.Serialize(storageItems));
            OnCartChanged?.Invoke();
        }
    }

    public async Task<int> GetCartItemCountAsync()
    {
        try
        {
            var items = await GetCartItemsAsync();
            return items.Sum(i => i.Quantity);
        }
        catch
        {
            return 0;
        }
    }
    
    private class IDQuantityPair
    {
        public int CardId { get; set; }
        public int Quantity { get; set; }
    }
}