using Microsoft.AspNetCore.Mvc;
using RupeeWise.Server.DTO;

namespace RupeeWise.Server.Interfaces
{
    public interface IBankCommands
    {
        Task AddUpdateBankInfoAsync(BankInfo bankInfo);
        Task<double> DepositBankAmountAsync(string accountNumber, double amount);

        Task<double> WithdrawBankAmountAsync(string accountNumber, double amount);

        Task TransferBankAmountAsync(string fromBankAccount, string toBankAccount, double transferAmount);

    }
}
