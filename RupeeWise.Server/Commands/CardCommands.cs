using Microsoft.EntityFrameworkCore;
using RupeeWise.Server.DAO;
using RupeeWise.Server.DTO;
using RupeeWise.Server.Interfaces;
using RupeeWise.Server.Repository;

namespace RupeeWise.Server.Commands
{
    public class CardCommands(IRepository repository, ILogger<CardCommands> logger) : ICardCommands
    {
        public async Task AddUpdateCardInfoAsync(CardInfo cardInfo)
        {
            logger.LogDebug("AddUpdateCardInfoAsync called with {@CardInfo}", cardInfo);

            CardMaster? card = await repository.GetTrackedCardMasterQueryable().Where(c => c.CardNumber == cardInfo.CardNumber).FirstOrDefaultAsync();
            if (card == null)
            {
                await AddCardInfoAsync(cardInfo);
                logger.LogDebug("AddCardInfoAsync completed. New CardNumber: {CardNumber}", cardInfo.CardNumber);
            }
            else
            {
                card.Name = cardInfo.Name ?? string.Empty;
                card.Limit = cardInfo.Limit ?? 0;
                await repository.SaveAsync();
                logger.LogDebug("AddUpdateCardInfoAsync saved changes for CardId {CardId}", cardInfo.CardNumber);
            }

        }

        public async Task DeleteCardInfoAsync(string cardNumber)
        {
            logger.LogDebug("DeleteCardInfoAsync called for CardNumber {CardNumber}", cardNumber);
            await repository.DeleteCardAsync(cardNumber);
            logger.LogDebug("DeleteCardInfoAsync completed for CardNumber {CardNumber}", cardNumber);
        }


        private async Task AddCardInfoAsync(CardInfo cardInfo)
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
            logger.LogDebug("AddCardInfoAsync inserted new card with CardNumber {CardNumber}", newCard.CardNumber);
        }

        private async Task<bool> IsCardDuplicate(string name)
        {
            logger.LogDebug("IsCardDuplicate check for Name {Name}", name);
            return await repository.GetCardMasterQueryable().AnyAsync(x => x.Name == name);
        }
    }
}
