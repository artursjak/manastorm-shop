using ManaStorm.Data;
using ManaStorm.Models;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace ManaStorm.Services
{
    public interface ICardService
    {
        Task<List<Card>> GetCardsAsync(int count = 10);
    }

    public class CardService : ICardService
    {
        private readonly MyDbContext _dbContext;

        public CardService(MyDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<List<Card>> GetCardsAsync(int count = 10)
        {
            return await _dbContext.Set<Card>()
                .OrderBy(c => c.Name)
                .Take(count)
                .ToListAsync();
        }
    }
    
}