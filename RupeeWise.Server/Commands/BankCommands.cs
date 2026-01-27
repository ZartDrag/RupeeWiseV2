using Microsoft.EntityFrameworkCore;
using RupeeWise.Server.DAO;
using RupeeWise.Server.DTO;
using RupeeWise.Server.Interfaces;
using RupeeWise.Server.Repository;
using System.Dynamic;

namespace RupeeWise.Server.Commands
{
    public class BankCommands(IRepository repository, ILogger<BankCommands> logger) : IBankCommands
    {
        public async Task AddUpdateBankInfoAsync(BankInfo bankInfo)
        {
            logger.LogDebug("AddUpdateBankInfoAsync called with {@bankInfo}", bankInfo);
            BankMaster? bank = await repository.GetTrackedBankMasterQueryable().Where(b => b.AccountNumber == bankInfo.AccountNumber).FirstOrDefaultAsync();
            if (bank == null)
            {
                BankMaster newbank = new BankMaster(bankInfo);
                await repository.InsertBankInfoAsync(newbank);
                await repository.SaveAsync();
                logger.LogDebug("AddUpdateBankInfoAsync inserted new bank with AccountNumber {AccountNumber}", newbank.AccountNumber);
            }
            else
            {
                bank.BankName = bankInfo.BankName?? string.Empty;
                bank.Balance = bankInfo.Balance?? 0;
                await repository.SaveAsync();
                logger.LogDebug("AddUpdateBankInfoAsync saved changes for AccountNumber {AccountNumber}", bankInfo.AccountNumber);
            }
        }

        public async Task<double> DepositBankAmountAsync(string accountNumber, double amount)
        {
            logger.LogDebug("DepositBankAmountAsync called with {amount} for {AccountNumber}", amount, accountNumber);
            BankMaster? bank = await repository.GetTrackedBankMasterQueryable().Where(b => b.AccountNumber == accountNumber).FirstOrDefaultAsync();
            if(bank != null)
            {
                bank.Balance += amount;
                await repository.SaveAsync();
                logger.LogDebug("DepositBankAmountAsync updated balance {balance} for AccountNumber {AccountNumber}", bank.Balance, accountNumber);
                return bank.Balance;
            }
            else
            {
                logger.LogWarning("DepositBankAmountAsync: Bank Account doest exist: {AccountNumber}", accountNumber);
                throw new RupeeWiseException(System.Net.HttpStatusCode.BadRequest, "Bank with this accountNumber doest exists");
            }
        }

        public async Task<double> WithdrawBankAmountAsync(string accountNumber, double amount)
        {
            logger.LogDebug("WithdrawBankAmountAsync called with {amount} for {AccountNumber}", amount, accountNumber);
            BankMaster? bank = await repository.GetTrackedBankMasterQueryable().Where(b => b.AccountNumber == accountNumber).FirstOrDefaultAsync();
            if (bank != null)
            {
                bank.Balance -= amount;
                await repository.SaveAsync();
                logger.LogDebug("WithdrawBankAmountAsync updated balance {balance} for AccountNumber {AccountNumber}", bank.Balance, accountNumber);
                return bank.Balance;
            }
            else
            {
                logger.LogWarning("WithdrawBankAmountAsync: Bank Account doest exist: {AccountNumber}", accountNumber);
                throw new RupeeWiseException(System.Net.HttpStatusCode.BadRequest, "Bank with this accountNumber doest exists");
            }
        }
    }
}
