using Microsoft.EntityFrameworkCore;
using RupeeWise.Server.DAO;
using RupeeWise.Server.DTO;
using RupeeWise.Server.Interfaces;
using RupeeWise.Server.Repository;
using System.Dynamic;
using static RupeeWise.Server.DTO.BankRequests;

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
                card.Name = cardInfo.Name;
                card.Limit = (double)cardInfo.Limit!;
                card.BillingCycle = (int)cardInfo.BillingCycle!;
                card.AvailableLimit = cardInfo.AvailableLimit ?? (double)cardInfo.Limit!;
                await repository.SaveAsync();
                logger.LogDebug("AddUpdateCardInfoAsync saved changes for CardId {CardId}", cardInfo.CardNumber);
            }

        }

        public async Task DeleteCardInfoAsync(string cardNumber)
        {
            logger.LogDebug("DeleteCardInfoAsync called for CardNumber {CardNumber}", cardNumber);
            CardMaster? card = await repository.GetTrackedCardMasterQueryable().Where(c => c.CardNumber == cardNumber).FirstOrDefaultAsync();
            if (card != null)
            {
                repository.RemoveCard(card);
                await repository.SaveAsync();
                logger.LogDebug("DeleteCardInfoAsync completed for CardNumber {CardNumber}", cardNumber);
            }
            else
            {
                throw new RupeeWiseException(System.Net.HttpStatusCode.BadRequest, $"DeleteCardInfoAsync: Card with the '{cardNumber}' cardNumber doest exists");
            }
        }


        private async Task AddCardInfoAsync(CardInfo cardInfo)
        {
            logger.LogDebug("AddCardInfoAsync called with Name {Name}", cardInfo.Name);

            if (await IsCardDuplicate(cardInfo.Name))
            {
                throw new RupeeWiseException(System.Net.HttpStatusCode.BadRequest, $"AddCardInfoAsync: A card with the name '{cardInfo.Name}' already exists");
            }

            CardMaster newCard = new CardMaster(cardInfo);
            await repository.InsertCardInfoAsync(newCard);
            await repository.SaveAsync();
            logger.LogDebug("AddCardInfoAsync inserted new card with CardNumber {CardNumber}", newCard.CardNumber);
        }

        public Task<double> CardRepaymentAsync(CardRepayRequest cardRepayRequest)
        {
            return repository.ExecuteInTransactionAsync(() => RepayCardAsync(cardRepayRequest));
        }

        private async Task<double> RepayCardAsync(CardRepayRequest cardRepayRequest)
        {
            CardMaster? card = await repository.GetTrackedCardMasterQueryable().Where(c => c.CardNumber == cardRepayRequest.CardNumber).FirstOrDefaultAsync();
            if(card != null)
            {
                card.AvailableLimit += (double)cardRepayRequest.RepaymentAmount!;
                await repository.SaveAsync();
                return card.AvailableLimit;
            }
            else
            {
                throw new RupeeWiseException(System.Net.HttpStatusCode.BadRequest, $"CardRepaymentAsync: Card with the '{cardRepayRequest.CardNumber}' cardNumber doest exists");
            }
        }

        public async Task<double> CardRepaymentAsync(int paymentId, double amount)
        {
            CardMaster? card = await repository.GetTrackedCardMasterQueryable().Where(c => c.Id == paymentId).FirstOrDefaultAsync();
            if (card != null)
            {
                card.AvailableLimit += amount;
                return card.AvailableLimit;
            }
            else
            {
                throw new RupeeWiseException(System.Net.HttpStatusCode.BadRequest, $"CardRepaymentAsync: Card with the '{paymentId}' paymentId doest exists");
            }
        }

        public Task<double> ConsumeCardLimitAsync(CardRepayRequest cardRepayRequest)
        {
            return repository.ExecuteInTransactionAsync(() => ConsumeCardAsync(cardRepayRequest));
        }

        private async Task<double> ConsumeCardAsync(CardRepayRequest cardRepayRequest)
        {
            CardMaster? card = await repository.GetTrackedCardMasterQueryable().Where(c => c.CardNumber == cardRepayRequest.CardNumber).FirstOrDefaultAsync();
            if (card != null)
            {
                card.AvailableLimit -= (double)cardRepayRequest.RepaymentAmount!;
                await repository.SaveAsync();
                return card.AvailableLimit;
            }
            else
            {
                throw new RupeeWiseException(System.Net.HttpStatusCode.BadRequest, $"ConsumeCardLimitAsync: Card with the '{cardRepayRequest.CardNumber}' cardNumber doest exists");
            }
        }

        public async Task<double> ConsumeCardLimitAsync(int paymentId, double amount)
        {
            CardMaster? card = await repository.GetTrackedCardMasterQueryable().Where(c => c.Id == paymentId).FirstOrDefaultAsync();
            if (card != null)
            {
                card.AvailableLimit -= amount;
                return card.AvailableLimit;
            }
            else
            {
                throw new RupeeWiseException(System.Net.HttpStatusCode.BadRequest, $"ConsumeCardLimitAsync: Card with the '{paymentId}' paymentId doest exists");
            }
        }

        private async Task<bool> IsCardDuplicate(string name)
        {
            logger.LogDebug("IsCardDuplicate check for Name {Name}", name);
            return await repository.GetCardMasterQueryable().AnyAsync(x => x.Name == name);
        }
    }
}
