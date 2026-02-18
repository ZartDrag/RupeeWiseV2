using RupeeWise.Server.DTO;

namespace RupeeWise.Server.Interfaces
{
    public interface ICashCommands
    {
        Task AddCashAsync(CashInfo cashInfo);
        Task DeleteCashInfoAsync(int cashId);
    }
}
