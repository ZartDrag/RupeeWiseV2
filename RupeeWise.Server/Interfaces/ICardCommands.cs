using RupeeWise.Server.DTO;

namespace RupeeWise.Server.Interfaces
{
    public interface ICardCommands
    {
        Task AddUpdateCardInfoAsync(CardInfo cardInfo);

        Task DeleteCardInfoAsync(string cardNumber);
    }
}
