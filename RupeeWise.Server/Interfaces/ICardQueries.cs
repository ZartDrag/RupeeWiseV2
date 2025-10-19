using RupeeWise.Server.DTO;

namespace RupeeWise.Server.Interfaces
{
    public interface ICardQueries
    {
        Task<Dictionary<string, double>> GetAllCardLimitsAsync();

        Task<List<CardInfo>> GetAllCardInfoAsync();
    }
}
