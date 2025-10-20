using Microsoft.EntityFrameworkCore;
using RupeeWise.Server.DAO;
using RupeeWise.Server.DTO;
using RupeeWise.Server.Interfaces;
using RupeeWise.Server.Repository;

namespace RupeeWise.Server.Commands
{
    public class CardCommands(IRepository repository, ILogger<CardCommands> logger) : ICardCommands
    {
        public async Task<int> AddUpdateCardInfoAsync(CardInfo cardInfo)
        {
            logger.LogDebug("AddUpdateCardInfoAsync called with {@CardInfo}", cardInfo);

            if (cardInfo.Id > 0)
            {
                await UpdateCardInfoAsync(cardInfo);
                logger.LogDebug("UpdateCardInfoAsync completed for CardId {CardId}", cardInfo.Id);
                return cardInfo.Id;
            }

            int newId = await AddCardInfoAsync(cardInfo);
            logger.LogDebug("AddCardInfoAsync completed. New CardId: {CardId}", newId);
            return newId;
        }

        public async Task DeleteCardInfoAsync(int cardId)
        {
            logger.LogDebug("DeleteCardInfoAsync called for CardId {CardId}", cardId);
            await repository.DeleteCardAsync(cardId);
            logger.LogDebug("DeleteCardInfoAsync completed for CardId {CardId}", cardId);
        }

        private async Task UpdateCardInfoAsync(CardInfo cardInfo)
        {
            logger.LogDebug("UpdateCardInfoAsync called for CardId {CardId}", cardInfo.Id);
            CardMaster? card = await repository.GetTrackedCardMasterQueryable().Where(c => c.Id == cardInfo.Id).FirstOrDefaultAsync();

            if (card == null)
            {
                logger.LogWarning("UpdateCardInfoAsync: Card with Id {CardId} not found", cardInfo.Id);
                throw new RupeeWiseException(System.Net.HttpStatusCode.BadRequest, "Card with the given Id does not exists");
            }

            card.Name = cardInfo.Name ?? string.Empty;
            card.Limit = cardInfo.Limit ?? 0;
            await repository.SaveAsync();
            logger.LogDebug("UpdateCardInfoAsync saved changes for CardId {CardId}", cardInfo.Id);
        }

        private async Task<int> AddCardInfoAsync(CardInfo cardInfo)
        {
            logger.LogDebug("AddCardInfoAsync called with Name {Name}", cardInfo.Name);

            if (await IsCardDuplicate(cardInfo.Name))
            {
                logger.LogWarning("AddCardInfoAsync: Duplicate card name detected: {Name}", cardInfo.Name);
                throw new RupeeWiseException(System.Net.HttpStatusCode.BadRequest, "A card with this name already exists");
            }

            CardMaster newCard = new CardMaster(cardInfo);
            await repository.InsertCardInfoAsync(newCard);
            await repository.SaveAsync();
            logger.LogDebug("AddCardInfoAsync inserted new card with Id {CardId}", newCard.Id);
            return newCard.Id;
        }

        private async Task<bool> IsCardDuplicate(string name)
        {
            logger.LogDebug("IsCardDuplicate check for Name {Name}", name);
            return await repository.GetCardMasterQueryable().AnyAsync(x => x.Name == name);
        }
    }
}
