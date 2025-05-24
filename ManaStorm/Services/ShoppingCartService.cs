using System.Text.Json;
using ManaStorm.ModelsDTO;
using ManaStorm.Models;

namespace ManaStorm.Services
{
    public class ShoppingCartService : IShoppingCartService
    {
        private const string CART_STORAGE_KEY = "manastorm-cart";
        private readonly ILocalStorageService _localStorageService;
        private List<CartItemDTO> _cartItems = new();
        private bool _isInitialized = false;

        public event Action OnCartUpdated;

        public ShoppingCartService(ILocalStorageService localStorageService)
        {
            _localStorageService = localStorageService;
        }

        public async Task<List<CartItemDTO>> GetCartItemsAsync()
        {
            if (!_isInitialized)
            {
                await LoadCartFromLocalStorageAsync();
                _isInitialized = true;
            }

            return _cartItems;
        }

        public async Task AddToCartAsync(CartItemDTO item)
        {
            if (!_isInitialized)
            {
                await LoadCartFromLocalStorageAsync();
                _isInitialized = true;
            }
            
            var existingItem = _cartItems.FirstOrDefault(i => i.CardId == item.CardId);
            if (existingItem == null)
            {
                _cartItems.Add(item);
                await SaveCartToLocalStorageAsync();
                OnCartUpdated?.Invoke();
            }
        }

        public async Task RemoveFromCartAsync(long cardId)
        {
            _cartItems.RemoveAll(i => i.CardId == cardId);
            await SaveCartToLocalStorageAsync();
            OnCartUpdated?.Invoke();
        }

        public async Task ClearCartAsync()
        {
            _cartItems.Clear();
            await SaveCartToLocalStorageAsync();
            OnCartUpdated?.Invoke();
        }
        public List<CartItemDTO> ApplyFilters(List<CartItemDTO> items, CardFilterModel filters)
        {
            if (filters == null) return items;

            var filteredItems = new List<CartItemDTO>(items);
            
            if (!string.IsNullOrWhiteSpace(filters.SearchText))
            {
                string searchText = filters.SearchText.ToLower();
                filteredItems = filteredItems.Where(item =>
                    item.CardName?.ToLower().Contains(searchText) == true).ToList();
            }
            
            if (filters.IsWhite || filters.IsBlue || filters.IsBlack ||
                filters.IsRed || filters.IsGreen || filters.IsColorless)
            {
                filteredItems = filteredItems.Where(item =>
                    (filters.IsWhite && item.Colors?.Contains("W") == true) ||
                    (filters.IsBlue && item.Colors?.Contains("U") == true) ||
                    (filters.IsBlack && item.Colors?.Contains("B") == true) ||
                    (filters.IsRed && item.Colors?.Contains("R") == true) ||
                    (filters.IsGreen && item.Colors?.Contains("G") == true) ||
                    (filters.IsColorless && (item.Colors == null || item.Colors.Length == 0))
                ).ToList();
            }
            if (!string.IsNullOrEmpty(filters.SelectedCardType))
            {
                filteredItems = filteredItems.Where(item =>
                    item.TypeLine?.Contains(filters.SelectedCardType, StringComparison.OrdinalIgnoreCase) == true
                ).ToList();
            }
            
            if (!string.IsNullOrEmpty(filters.SelectedRarity))
            {
                filteredItems = filteredItems.Where(item =>
                    item.Rarity?.Equals(filters.SelectedRarity, StringComparison.OrdinalIgnoreCase) == true
                ).ToList();
            }
            
            if (filters.MinManaValue > 0)
            {
                filteredItems = filteredItems.Where(item =>
                    item.ManaValue >= filters.MinManaValue
                ).ToList();
            }

            if (filters.MaxManaValue > 0)
            {
                filteredItems = filteredItems.Where(item =>
                    item.ManaValue <= filters.MaxManaValue
                ).ToList();
            }
            
            if (filters.MinPower > 0)
            {
                filteredItems = filteredItems.Where(item =>
                    item.Power >= filters.MinPower
                ).ToList();
            }

            if (filters.MaxPower > 0)
            {
                filteredItems = filteredItems.Where(item =>
                    item.Power <= filters.MaxPower
                ).ToList();
            }
            
            if (filters.MinToughness > 0)
            {
                filteredItems = filteredItems.Where(item =>
                    item.Toughness >= filters.MinToughness
                ).ToList();
            }

            if (filters.MaxToughness > 0)
            {
                filteredItems = filteredItems.Where(item =>
                    item.Toughness <= filters.MaxToughness
                ).ToList();
            }

            return filteredItems.OrderBy(item => item.CardName).ToList();
        }

        public string GetColorName(string colorCode)
        {
            return colorCode switch
            {
                "W" => "White",
                "U" => "Blue",
                "B" => "Black",
                "R" => "Red",
                "G" => "Green",
                _ => colorCode
            };
        }

        private async Task LoadCartFromLocalStorageAsync()
        {
            try
            {
                var cartJson = await _localStorageService.GetItemAsStringAsync(CART_STORAGE_KEY);

                if (!string.IsNullOrEmpty(cartJson))
                {
                    var options = new JsonSerializerOptions
                    {
                        PropertyNameCaseInsensitive = true
                    };
            
                    var deserializedItems = JsonSerializer.Deserialize<List<CartItemDTO>>(cartJson, options);
                    if (deserializedItems != null)
                    {
                        _cartItems = deserializedItems;
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error loading cart items: {ex.Message}");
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
            catch (Exception ex)
            {
                Console.WriteLine($"Error saving cart: {ex.Message}");
            }
        }
    }
}