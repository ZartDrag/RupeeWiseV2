using RupeeWise.Server.DAO;
using RupeeWise.Server.Interfaces;
using RupeeWise.Server.Repository;

namespace RupeeWise.Server.Commands
{
    public class CardCommands(IRepository repository) : ICardCommands
    {
        public async Task AddCardInfo(CardMaster cardInfo)
        {
            Utils.Utils.EnsureNotNull(cardInfo);
            await repository.InsertCardInfo(cardInfo);
        }
    }
}
