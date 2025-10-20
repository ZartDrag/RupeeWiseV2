using RupeeWise.Server.DTO;

namespace RupeeWise.Server.Interfaces
{
    public interface ICardCommands
    {
        Task<int> AddUpdateCardInfoAsync(CardInfo cardInfo);

        Task DeleteCardInfoAsync(int cardId);
    }
}
