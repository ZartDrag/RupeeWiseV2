using RupeeWise.Server.DTO;

namespace RupeeWise.Server.Interfaces
{
    public interface IBankQueries
    {
        Task<List<BankInfo>> GetAllBanksInfoAsync();
        Task<BankInfo?> GetBankInfoAsync(string accountNumber);
    }
}
