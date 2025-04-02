using ManaStorm.Data;
using ManaStorm.Models;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ManaStorm.ModelsDTO;

namespace ManaStorm.Services
{
    public interface ICardService
    {
        Task<Card> GetCardByIdAsync(long cardId);
        Task<List<CardDTO>> GetCardsAsync(
            int pageSize,
            int pageNumber,
            string searchText,
            string cardType,
            string rarity,
            bool isWhite,
            bool isBlue,
            bool isBlack,
            bool isRed,
            bool isGreen,
            bool isColorless,
            int minManaValue,
            int maxManaValue,
            int minPower,
            int maxPower,
            int minToughness,
            int maxToughness);
    }

    public class CardService : ICardService
    {
        private readonly MyDbContext _dbContext;
        private readonly CardCacheService _cardCacheService;

        public CardService(MyDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<List<CardDTO>> GetCardsAsync(
            int pageSize,
            int pageNumber,
            string searchText,
            string cardType,
            string rarity,
            bool isWhite,
            bool isBlue,
            bool isBlack,
            bool isRed,
            bool isGreen,
            bool isColorless,
            int minManaValue,
            int maxManaValue,
            int minPower,
            int maxPower,
            int minToughness,
            int maxToughness)
        {
            
            var allCards = await _cardCacheService.GetAllCardsAsync(); // Ensure it's not null

            var filteredCards = allCards
                .Where(c => string.IsNullOrEmpty(searchText) || c.Name.Contains(searchText, StringComparison.OrdinalIgnoreCase))
                .Where(c => string.IsNullOrEmpty(cardType) || c.Type.Contains(cardType, StringComparison.OrdinalIgnoreCase))
                .Where(c => string.IsNullOrEmpty(rarity) || c.RarityCode == rarity)
                .Where(c =>
                    (!isWhite || c.Color.Contains("White")) &&
                    (!isBlue || c.Color.Contains("Blue")) &&
                    (!isBlack || c.Color.Contains("Black")) &&
                    (!isRed || c.Color.Contains("Red")) &&
                    (!isGreen || c.Color.Contains("Green")) &&
                    (!isColorless || c.Color.Contains("Colorless")))
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            return filteredCards ?? new List<CardDTO>(); // Ensure the return value is never null
        }


        public async Task<Card> GetCardByIdAsync(long cardId)
        {
            var card = await _dbContext.Cards
                .Include(c => c.CardColors)
                .ThenInclude(cc => cc.Color)
                .Include(c => c.CardTypes)
                .ThenInclude(ct => ct.Type)
                .Include(c => c.RarityCodeNavigation)
                .FirstOrDefaultAsync(c => c.Id == cardId);

            if (card == null)
            {
                throw new KeyNotFoundException($"Card with ID {cardId} not found.");
            }

            
            var cardDetails = new Card
            {
                Id = card.Id,
                Name = card.Name,
                Type = card.Type,
                RarityCode = card.RarityCodeNavigation?.Name,
                ManaCost = card.ConvertedManaCost,
                Power = card.Power,
                Toughness = card.Toughness,
                Text = card.Text,
                OriginalImageUrl = card.OriginalImageUrl,
                CardColors = card.CardColors
            };

            return cardDetails;
        }

        
    }
}