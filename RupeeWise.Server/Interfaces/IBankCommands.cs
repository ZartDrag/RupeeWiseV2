using RupeeWise.Server.DTO;

namespace RupeeWise.Server.Interfaces
{
    public interface IBankCommands
    {
        Task AddUpdateBankInfoAsync(BankInfo bankInfo);
        Task<double> DepositBankAmountAsync(string accountNumber, double amount);
    }
}
