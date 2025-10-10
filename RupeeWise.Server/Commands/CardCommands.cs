using Microsoft.EntityFrameworkCore;
using RupeeWise.Server.DAO;
using RupeeWise.Server.DTO;
using RupeeWise.Server.Interfaces;
using RupeeWise.Server.Repository;

namespace RupeeWise.Server.Commands
{
    public class CardCommands(IRepository repository) : ICardCommands
    {
        public async Task<int> AddUpdateCardInfoAsync(CardInfo cardInfo)
        {
            if (cardInfo.Id > 0)
            {
                await UpdateCardInfoAsync(cardInfo);
                return cardInfo.Id;
            }

            return await AddCardInfoAsync(cardInfo);
        }

        public async Task<Dictionary<string, double>> GetAllCardLimitsAsync()
        {
            Dictionary<string, double> cardLimits = await repository.GetCardMasterQueryable().ToDictionaryAsync(c => c.Name, c => c.Limit);
            return cardLimits;
        }

        public async Task<List<CardInfo>> GetAllCardInfoAsync()
        {
            return await repository.GetCardMasterQueryable().Select(c => c.GetAsCardInfo()).ToListAsync();
        }

        private async Task UpdateCardInfoAsync(CardInfo cardInfo)
        {
            CardMaster? card = await repository.GetTrackedCardMasterQueryable().Where(c => c.Id == cardInfo.Id).FirstOrDefaultAsync();

            if (card == null)
            {
                throw new RupeeWiseException(System.Net.HttpStatusCode.BadRequest, "Card with the given Id does not exists");
            }

            card.Name = cardInfo.Name ?? string.Empty;
            card.Limit = cardInfo.Limit ?? 0;
            await repository.SaveAsync();
        }

        private async Task<int> AddCardInfoAsync(CardInfo cardInfo)
        {
            if (await IsCardDuplicate(cardInfo.Name))
            {
                throw new RupeeWiseException(System.Net.HttpStatusCode.BadRequest, "A card with this name already exists");
            }

            CardMaster newCard = new CardMaster(cardInfo);
            await repository.InsertCardInfoAsync(newCard);
            await repository.SaveAsync();
            return newCard.Id;
        }

        private async Task<bool> IsCardDuplicate(string name)
        {
            return await repository.GetCardMasterQueryable().AnyAsync(x => x.Name == name);
        }
    }
}
