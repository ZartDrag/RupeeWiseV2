using Microsoft.EntityFrameworkCore;
using RupeeWise.Server.DAO;
using RupeeWise.Server.DTO;
using RupeeWise.Server.Interfaces;
using RupeeWise.Server.Repository;

namespace RupeeWise.Server.Commands
{
    public class CardCommands(IRepository repository) : ICardCommands
    {
        public async Task AddCardInfo(CardInfo cardInfo)
        {
            if (await IsCardDuplicate(cardInfo.Name))
            {
                throw new RupeeWiseException(System.Net.HttpStatusCode.BadRequest, "A card with this name already exists");
            }

            await repository.InsertCardInfoAsync(new CardMaster(cardInfo));
        }

        private async Task<bool> IsCardDuplicate(string name)
        {
            return await repository.GetCardMasterQueryable().AnyAsync(x => x.Name == name);
        }
    }
}
