using ManaStorm.Data;
                        using ManaStorm.Models;
                        using Microsoft.EntityFrameworkCore;
                        using System;
                        using System.Collections.Generic;
                        using System.Linq;
                        using System.Threading.Tasks;
                        
                        namespace ManaStorm.Services
                        {
                            public interface ICardService
                            {
                                Task<CardSearchResult> GetCardsAsync(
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
                        
                                public CardService(MyDbContext dbContext)
                                {
                                    _dbContext = dbContext;
                                }
                        
                                public async Task<CardSearchResult> GetCardsAsync(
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
                                    // Apply all database-side filters first
                                    var query = _dbContext.Set<Card>().AsQueryable();
                        
                                    // Text filters
                                    if (!string.IsNullOrEmpty(searchText))
                                    {
                                        query = query.Where(c => c.Name.Contains(searchText) || c.Text.Contains(searchText));
                                    }
                        
                                    if (!string.IsNullOrEmpty(cardType))
                                    {
                                        query = query.Where(c => c.Type.Contains(cardType));
                                    }
                        
                                    // Rarity filter
                                    if (!string.IsNullOrEmpty(rarity))
                                    {
                                        query = query.Where(c => c.RarityCodeNavigation.Name == rarity);
                                    }
                        
                                    // Color filters
                                    if (isWhite || isBlue || isBlack || isRed || isGreen || isColorless)
                                    {
                                        query = query.Where(c =>
                                            (isWhite && c.CardColors.Any(cc => cc.Color.Code == "W")) ||
                                            (isBlue && c.CardColors.Any(cc => cc.Color.Code == "U")) ||
                                            (isBlack && c.CardColors.Any(cc => cc.Color.Code == "B")) ||
                                            (isRed && c.CardColors.Any(cc => cc.Color.Code == "R")) ||
                                            (isGreen && c.CardColors.Any(cc => cc.Color.Code == "G")) ||
                                            (isColorless && !c.CardColors.Any())
                                        );
                                    }
                        
                                    // Execute query and pull results for client-side processing
                                    var filteredCards = await query.OrderBy(c => c.Name).ToListAsync();
                                    
                                    // Apply client-side filters using List operations instead of expression trees
                                    var results = filteredCards;
                        
                                    // Mana Value filter
                                    if (minManaValue > 0 || maxManaValue < 7)
                                    {
                                        results = results.Where(c => 
                                            !string.IsNullOrEmpty(c.ConvertedManaCost) && 
                                            double.TryParse(c.ConvertedManaCost, out double cmc) && 
                                            cmc >= minManaValue && cmc <= maxManaValue).ToList();
                                    }
                        
                                    // Power filter
                                    if (minPower > 0 || maxPower < 99)
                                    {
                                        results = results.Where(c => 
                                            !string.IsNullOrEmpty(c.Power) &&
                                            int.TryParse(c.Power, out int p) &&
                                            p >= minPower && p <= maxPower).ToList();
                                    }
                        
                                    // Toughness filter
                                    if (minToughness > 0 || maxToughness < 99)
                                    {
                                        results = results.Where(c => 
                                            !string.IsNullOrEmpty(c.Toughness) &&
                                            int.TryParse(c.Toughness, out int t) &&
                                            t >= minToughness && t <= maxToughness).ToList();
                                    }
                        
                                    // Get total count for pagination
                                    var totalCount = results.Count;
                                    var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);
                        
                                    // Apply pagination
                                    var cards = results
                                        .Skip((pageNumber - 1) * pageSize)
                                        .Take(pageSize)
                                        .ToList();
                        
                                    return new CardSearchResult
                                    {
                                        Cards = cards,
                                        TotalPages = totalPages > 0 ? totalPages : 1
                                    };
                                }
                            }
                        }