using Microsoft.AspNetCore.Mvc;
using RupeeWise.Server.DTO;
using static RupeeWise.Server.DTO.BankRequests;

namespace RupeeWise.Server.Interfaces
{
    public interface IBankCommands
    {
        Task AddUpdateBankInfoAsync(BankInfo bankInfo);
        Task<double> DepositBankAmountAsync(AccountAmountRequest accountAmountRequest);
        Task<double> DepositBankAmountAsync(int paymentId, double amount);
        Task<double> WithdrawBankAmountAsync(AccountAmountRequest accountAmountRequest);
        Task<double> WithdrawBankAmountAsync(int paymentId, double amount);

        Task<Dictionary<string, double>> TransferBankAmountAsync(TransferRequest transferRequest);

        Task DeleteBankInfoAsync(string accountNumber);

    }
}
