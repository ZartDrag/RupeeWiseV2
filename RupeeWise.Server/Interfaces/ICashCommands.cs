using RupeeWise.Server.DTO;

namespace RupeeWise.Server.Interfaces
{
    public interface ICashCommands
    {
        Task<int> AddCashInfoAsync(CashInfo cashInfo);
        Task DeleteCashInfoAsync(int cashId);
        Task<double> AddCashAsync(CashRequest cashRequest, bool saveChanges = true);
        Task<double> DeductCashAsync(CashRequest cashRequest, bool saveChanges = true);
    }
}
