using RupeeWise.Server.DTO;

namespace RupeeWise.Server.Interfaces
{
    public interface ICardCommands
    {
        Task<int> AddUpdateCardInfoAsync(CardInfo cardInfo);

        Task<Dictionary<string, double>> GetAllCardLimitsAsync();

        Task<List<CardInfo>> GetAllCardInfoAsync();
    }
}
