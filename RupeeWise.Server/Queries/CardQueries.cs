using Microsoft.EntityFrameworkCore;
using RupeeWise.Server.DTO;
using RupeeWise.Server.Interfaces;
using RupeeWise.Server.Repository;

namespace RupeeWise.Server.Queries
{
    public class CardQueries(IRepository repository, ILogger<CardQueries> logger) : ICardQueries
    {
        public async Task<Dictionary<string, double>> GetAllCardLimitsAsync()
        {
            logger.LogDebug("GetAllCardLimitsAsync Called");
            Dictionary<string, double> cardLimits = await repository.GetCardMasterQueryable().ToDictionaryAsync(c => c.Name, c => c.Limit);
            logger.LogDebug("Fetched {Count} enteries from the DB", cardLimits.Count);
            return cardLimits;
        }

        public async Task<List<CardInfo>> GetAllCardInfoAsync()
        {
            logger.LogDebug("GetAllCardInfoAsync Called");
            List<CardInfo> cardInfo = await repository.GetCardMasterQueryable().Select(c => c.GetAsCardInfo()).ToListAsync();
            logger.LogDebug("Fetched {Count} enteries from the DB", cardInfo.Count);
            return cardInfo;
        }
    }
}
