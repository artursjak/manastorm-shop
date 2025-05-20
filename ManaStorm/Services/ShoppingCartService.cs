using System.Text.Json;
using ManaStorm.ModelsDTO;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace ManaStorm.Services
{
    public class ShoppingCartService
    {
        private const string CART_STORAGE_KEY = "manastorm-cart";
        private readonly IManaStormLocalStorageService _localStorageService;
        private List<CartItemDTO> _cartItems = new();

        public event Action? OnCartUpdated;

        public ShoppingCartService(IManaStormLocalStorageService localStorageService)
        {
            _localStorageService = localStorageService;
        }

        public async Task InitializeAsync()
        {
            await LoadCartFromLocalStorageAsync();
        }

        public IReadOnlyList<CartItemDTO> GetCartItems()
        {
            return _cartItems.AsReadOnly();
        }

        public int GetTotalQuantity()
        {
            return _cartItems.Sum(item => item.Quantity);
        }

        public async Task AddToCartAsync(CartItemDTO newItem)
        {
            var existingItem = _cartItems.FirstOrDefault(item => item.CardId == newItem.CardId);
            if (existingItem != null)
            {
                existingItem.Quantity += newItem.Quantity;
            }
            else
            {
                _cartItems.Add(newItem);
            }

            await SaveCartToLocalStorageAsync();
            NotifyCartUpdated();
        }

        public async Task UpdateQuantityAsync(long cardId, int newQuantity)
        {
            var item = _cartItems.FirstOrDefault(i => i.CardId == cardId);
            if (item != null)
            {
                if (newQuantity <= 0)
                {
                    _cartItems.Remove(item);
                }
                else
                {
                    item.Quantity = newQuantity;
                }

                await SaveCartToLocalStorageAsync();
                NotifyCartUpdated();
            }
        }

        public async Task RemoveFromCartAsync(long cardId)
        {
            _cartItems.RemoveAll(item => item.CardId == cardId);
            await SaveCartToLocalStorageAsync();
            NotifyCartUpdated();
        }

        private async Task LoadCartFromLocalStorageAsync()
        {
            try
            {
                var cartJson = await _localStorageService.GetItemAsStringAsync(CART_STORAGE_KEY);
                if (!string.IsNullOrEmpty(cartJson))
                {
                    _cartItems = JsonSerializer.Deserialize<List<CartItemDTO>>(cartJson, new JsonSerializerOptions
                    {
                        PropertyNameCaseInsensitive = true
                    }) ?? new List<CartItemDTO>();
                }
            }
            catch
            {
                _cartItems = new List<CartItemDTO>();
            }
        }

        private async Task SaveCartToLocalStorageAsync()
        {
            try
            {
                var cartJson = JsonSerializer.Serialize(_cartItems);
                await _localStorageService.SetItemAsStringAsync(CART_STORAGE_KEY, cartJson);
            }
            catch
            {
                // Log or handle errors as needed
            }
        }

        private void NotifyCartUpdated()
        {
            OnCartUpdated?.Invoke();
        }
    }
}