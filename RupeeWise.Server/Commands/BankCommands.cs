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
                throw new RupeeWiseException(System.Net.HttpStatusCode.BadRequest, $"DepositBankAmountAsync: Bank with the '{accountNumber}' accountNumber doest exists");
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
                throw new RupeeWiseException(System.Net.HttpStatusCode.BadRequest, $"WithdrawBankAmountAsync: Bank with the accountNumber '{accountNumber}' doest exists");
            }
        }

        public async Task<Dictionary<string, double>> TransferBankAmountAsync(string fromBankAccount, string toBankAccount, double transferAmount)
        {
            logger.LogDebug("TransferBankAmount called to transfer {transferAmount} from {fromBankAccount} to {toBankAccount}", transferAmount, fromBankAccount, toBankAccount);
            BankMaster? fromBank = await repository.GetTrackedBankMasterQueryable().Where(b => b.AccountNumber == fromBankAccount).FirstOrDefaultAsync();
            BankMaster? toBank = await repository.GetTrackedBankMasterQueryable().Where(b => b.AccountNumber == toBankAccount).FirstOrDefaultAsync();
            if(fromBank != null && toBank != null)
            {
                fromBank.Balance -= transferAmount;
                toBank.Balance += transferAmount;
                await repository.SaveAsync();

                logger.LogDebug("TransferBankAmount transferred {transferAmount} from {fromBankAccount} to {toBankAccount}", transferAmount, fromBankAccount, toBankAccount);

                return new Dictionary<string, double>
                {
                    {fromBankAccount, fromBank.Balance},
                    {toBankAccount, toBank.Balance}
                };
            }
            else
            {
                throw new RupeeWiseException(System.Net.HttpStatusCode.BadRequest, $"TransferBankAmountAsync failed: One or both bank accounts do not exist. FromAccount: {fromBankAccount}, ToAccount: {toBankAccount}");
            }
        }

        public async Task DeleteBankInfoAsync(string accountNumber)
        {
            logger.LogInformation("DeleteBankInfoAsync called for AccountNumber {AccountNumber}", accountNumber);
            await repository.DeleteBankAsync(accountNumber);
            logger.LogInformation("DeleteBankInfoAsync completed for AccountNumber {AccountNumber}", accountNumber);

        }
    }
}
