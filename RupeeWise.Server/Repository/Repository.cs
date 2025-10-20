using Microsoft.EntityFrameworkCore;
using RupeeWise.Server.DAO;

namespace RupeeWise.Server.Repository
{
    public class Repository(RupeeWiseDbContext _dbContext) : IRepository
    {
        public Task SaveAsync()
        {
            return _dbContext.SaveChangesAsync();
        }

        public IQueryable<CardMaster> GetCardMasterQueryable()
        {
            return _dbContext.CardMasters.AsNoTracking();
        }

        public IQueryable<CardMaster> GetTrackedCardMasterQueryable()
        {
            return _dbContext.CardMasters;
        }

        public async Task DeleteCardAsync(int cardId)
        {
            await _dbContext.CardMasters.Where(c => c.Id == cardId).ExecuteDeleteAsync();
        }

        public async Task InsertCardInfoAsync(CardMaster cardInfo)
        {
            await _dbContext.CardMasters.AddAsync(cardInfo);
        }
    }
}
