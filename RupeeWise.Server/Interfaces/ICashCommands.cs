using RupeeWise.Server.DTO;

namespace RupeeWise.Server.Interfaces
{
    public interface ICashCommands
    {
        Task<int> AddCashInfoAsync(CashInfo cashInfo);
        Task DeleteCashInfoAsync(int cashId);
        Task<double> AddCashAsync(CashRequest cashRequest);
        Task<double> DeductCashAsync(CashRequest cashRequest);
    }
}
