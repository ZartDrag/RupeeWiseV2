using RupeeWise.Server.DTO;

namespace RupeeWise.Server.Interfaces
{
    public interface ICashQueries
    {
        Task<List<CashInfo>> GetCashInfoAsync();
    }
}
