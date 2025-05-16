using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using ManaStorm.Data;
using ManaStorm.Models;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.EntityFrameworkCore;

namespace ManaStorm.Services
{
    public class ShoppingCartService
    {
        private readonly MyDbContext _context;
        private readonly AuthenticationStateProvider _authStateProvider;
        
        // Event that components can subscribe to for cart updates
        public event Action OnCartChanged;

        public ShoppingCartService(MyDbContext context, AuthenticationStateProvider authStateProvider)
        {
            _context = context;
            _authStateProvider = authStateProvider;
        }

        public async Task<List<CartItem>> GetCartItemsAsync()
        {
            var userId = await GetCurrentUserIdAsync();
            if (userId <= 0)
            {
                return new List<CartItem>();
            }

            return await _context.CartItems
                .Include(c => c.Card)
                .Where(c => c.UserId == userId)
                .ToListAsync();
        }

        public async Task AddToCartAsync(int cardId, int quantity = 1)
        {
            var userId = await GetCurrentUserIdAsync();
            if (userId <= 0)
            {
                return;
            }

            // Find if the card already exists in the cart
            var existingItem = await _context.CartItems
                .FirstOrDefaultAsync(ci => ci.UserId == userId && ci.CardId == cardId);

            if (existingItem != null)
            {
                // If item exists, update quantity
                existingItem.Quantity += quantity;
            }
            else
            {
                // If item doesn't exist, create new cart item
                var card = await _context.Cards.FindAsync((long)cardId);
                if (card != null)
                {
                    var cartItem = new CartItem
                    {
                        UserId = userId,
                        CardId = cardId,
                        Quantity = quantity,
                        CreatedAt = DateTime.Now
                    };
                    
                    await _context.CartItems.AddAsync(cartItem);
                }
            }

            await _context.SaveChangesAsync();
            OnCartChanged?.Invoke();
        }

        public async Task UpdateQuantityAsync(int cardId, int newQuantity)
        {
            var userId = await GetCurrentUserIdAsync();
            if (userId <= 0)
            {
                return;
            }

            var cartItem = await _context.CartItems
                .FirstOrDefaultAsync(ci => ci.UserId == userId && ci.CardId == cardId);

            if (cartItem != null)
            {
                if (newQuantity <= 0)
                {
                    // If new quantity is 0 or negative, remove the item
                    _context.CartItems.Remove(cartItem);
                }
                else
                {
                    // Otherwise update the quantity
                    cartItem.Quantity = newQuantity;
                }

                await _context.SaveChangesAsync();
                OnCartChanged?.Invoke();
            }
        }

        public async Task RemoveFromCartAsync(int cardId)
        {
            var userId = await GetCurrentUserIdAsync();
            if (userId <= 0)
            {
                return;
            }

            var cartItem = await _context.CartItems
                .FirstOrDefaultAsync(ci => ci.UserId == userId && ci.CardId == cardId);

            if (cartItem != null)
            {
                _context.CartItems.Remove(cartItem);
                await _context.SaveChangesAsync();
                OnCartChanged?.Invoke();
            }
        }

        public async Task ClearCartAsync()
        {
            var userId = await GetCurrentUserIdAsync();
            if (userId <= 0)
            {
                return;
            }

            var cartItems = await _context.CartItems
                .Where(ci => ci.UserId == userId)
                .ToListAsync();

            _context.CartItems.RemoveRange(cartItems);
            await _context.SaveChangesAsync();
            OnCartChanged?.Invoke();
        }

        private async Task<int> GetCurrentUserIdAsync()
        {
            var authState = await _authStateProvider.GetAuthenticationStateAsync();
            var user = authState.User;

            if (user.Identity.IsAuthenticated)
            {
                var userIdClaim = user.FindFirst(ClaimTypes.NameIdentifier);
                if (userIdClaim != null && int.TryParse(userIdClaim.Value, out int userId))
                {
                    return userId;
                }
            }

            return -1; // Invalid user ID
        }
    }
}