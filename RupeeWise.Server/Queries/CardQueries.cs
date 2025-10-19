using Microsoft.EntityFrameworkCore;
using RupeeWise.Server.DTO;
using RupeeWise.Server.Interfaces;
using RupeeWise.Server.Repository;

namespace RupeeWise.Server.Queries
{
    public class CardQueries(IRepository repository) : ICardQueries
    {
        public async Task<Dictionary<string, double>> GetAllCardLimitsAsync()
        {
            Dictionary<string, double> cardLimits = await repository.GetCardMasterQueryable().ToDictionaryAsync(c => c.Name, c => c.Limit);
            return cardLimits;
        }

        public async Task<List<CardInfo>> GetAllCardInfoAsync()
        {
            return await repository.GetCardMasterQueryable().Select(c => c.GetAsCardInfo()).ToListAsync();
        }
    }
}
