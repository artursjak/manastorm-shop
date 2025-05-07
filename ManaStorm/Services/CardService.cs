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
        Task<CardSearchResultDTO> GetCardsAsync(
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
        Task<List<string>> GetCardRaritiesAsync();
        Task<List<string>> GetCardTypesAsync();
    }

    public class CardService : ICardService
    {
        private readonly MyDbContext _dbContext;
        private readonly CardCacheService _cardCacheService;

        public CardService(MyDbContext dbContext, CardCacheService cardCacheService)
        {
            _dbContext = dbContext;
            _cardCacheService = cardCacheService;
        }

        public async Task<CardSearchResultDTO> GetCardsAsync(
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
            var allCards = await _cardCacheService.GetAllCardsAsync();

            var filteredCards = allCards
                .Where(c => string.IsNullOrEmpty(searchText) ||
                            c.Name.Contains(searchText, StringComparison.OrdinalIgnoreCase))
                // .Where(c => string.IsNullOrEmpty(cardType)
                //             || c.TypeList
                //                 .Any(t => t.Equals(cardType, StringComparison.OrdinalIgnoreCase)))
                .Where(c => {
                    bool hasType = string.IsNullOrEmpty(cardType) ||
                                   c.TypeList.Any(t => t.Equals(cardType, StringComparison.OrdinalIgnoreCase));
                    // Console.WriteLine($"Card: {c.Name}, CardType: {cardType}, TypeList: {string.Join(",", c.TypeList)}, Matches: {hasType}"); LOGGING
                    return hasType;
                })
                .Where(c => string.IsNullOrEmpty(rarity) || c.RarityCode == rarity)
                .Where(c =>
                    (!isWhite || c.Color.Contains("White")) &&
                    (!isBlue || c.Color.Contains("Blue")) &&
                    (!isBlack || c.Color.Contains("Black")) &&
                    (!isRed || c.Color.Contains("Red")) &&
                    (!isGreen || c.Color.Contains("Green")) &&
                    (!isColorless || c.Color.Contains("Colorless")))
                .Where(c => int.TryParse(c.ManaCost, out var manaCost) && manaCost >= minManaValue &&
                            manaCost <= maxManaValue)
                .Where(c => int.TryParse(c.Power, out var power) && power >= minPower && power <= maxPower)
                .Where(c => int.TryParse(c.Toughness, out var toughness) && toughness >= minToughness &&
                            toughness <= maxToughness);

            // Calculate total pages
            int totalCards = filteredCards.Count();
            int totalPages = (int)Math.Ceiling((double)totalCards / pageSize);

            var paginatedCards = filteredCards
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .Select(c => new CardDTO
                {
                    Id = c.Id,
                    Name = c.Name,
                    Type = string.Join(", ", c.TypeList),
                    RarityCode = c.RarityCode,
                    Power = c.Power,
                    Toughness = c.Toughness,
                    OriginalImageUrl = c.OriginalImageUrl,
                    Text = c.Text,
                    TypeList = c.TypeList
                })
                .ToList();

            return new CardSearchResultDTO
            {
                Cards = paginatedCards,
                TotalPages = totalPages
            };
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

        public async Task<List<string>> GetCardRaritiesAsync()
        {
            var allCards = await _cardCacheService.GetAllCardsAsync();
            return allCards
                .Select(c => c.RarityCode)
                .Distinct()
                .ToList();
        }

        public async Task<List<string>> GetCardTypesAsync()
            => await _dbContext.Types
                .OrderBy(t => t.Name)
                .Select(t => t.Name.Trim()) // Add Trim() here
                .Distinct()
                .ToListAsync();

}
}