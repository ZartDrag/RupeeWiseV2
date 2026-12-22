using Microsoft.EntityFrameworkCore;
using RupeeWise.Server.DAO;
using RupeeWise.Server.DTO;
using RupeeWise.Server.Interfaces;
using RupeeWise.Server.Repository;
using System.Dynamic;
using static RupeeWise.Server.DTO.BankRequests;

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

        public Task<double> DepositBankAmountAsync(AccountAmountRequest accountAmountRequest)
        {
            return repository.ExecuteInTransactionAsync(() => DepositBankAmountCoreAsync(accountAmountRequest));
        }

        private async Task<double> DepositBankAmountCoreAsync(AccountAmountRequest accountAmountRequest)
        {
            logger.LogDebug("DepositBankAmountAsync called with {amount} for {AccountNumber}", accountAmountRequest.Amount, accountAmountRequest.AccountNumber);
            BankMaster? bank = await repository.GetTrackedBankMasterQueryable().Where(b => b.AccountNumber == accountAmountRequest.AccountNumber).FirstOrDefaultAsync();
            if(bank != null)
            {
                bank.Balance += accountAmountRequest.Amount;
                await repository.SaveAsync();
                logger.LogDebug("DepositBankAmountAsync updated balance {balance} for AccountNumber {AccountNumber}", bank.Balance, accountAmountRequest.AccountNumber);
                return bank.Balance;
            }
            else
            {
                throw new RupeeWiseException(System.Net.HttpStatusCode.BadRequest, $"DepositBankAmountAsync: Bank with the '{accountAmountRequest.AccountNumber}' accountNumber doest exists");
            }
        }

        public async Task<double> DepositBankAmountAsync(int paymentId, double amount)
        {
            logger.LogDebug("DepositBankAmountAsync called with {amount} for {paymentId}", amount, paymentId);
            BankMaster? bank = await repository.GetTrackedBankMasterQueryable().Where(b => b.Id == paymentId).FirstOrDefaultAsync();
            if (bank != null)
            {
                bank.Balance += amount;
                logger.LogDebug("DepositBankAmountAsync updated balance {balance} for paymentId {paymentId}", bank.Balance, paymentId);
                return bank.Balance;
            }
            else
            {
                throw new RupeeWiseException(System.Net.HttpStatusCode.BadRequest, $"DepositBankAmountAsync: Bank with the '{paymentId}' paymentId doest exists");
            }
        }

        public Task<double> WithdrawBankAmountAsync(AccountAmountRequest accountAmountRequest)
        {
            return repository.ExecuteInTransactionAsync(() => WithdrawBankAmountCoreAsync(accountAmountRequest));
        }

        private async Task<double> WithdrawBankAmountCoreAsync(AccountAmountRequest accountAmountRequest)
        {
            logger.LogDebug("WithdrawBankAmountAsync called with {amount} for {AccountNumber}", accountAmountRequest.Amount, accountAmountRequest.AccountNumber);
            BankMaster? bank = await repository.GetTrackedBankMasterQueryable().Where(b => b.AccountNumber == accountAmountRequest.AccountNumber).FirstOrDefaultAsync();
            if (bank != null)
            {
                bank.Balance -= accountAmountRequest.Amount;
                await repository.SaveAsync();
                logger.LogDebug("WithdrawBankAmountAsync updated balance {balance} for AccountNumber {AccountNumber}", bank.Balance, accountAmountRequest.AccountNumber);
                return bank.Balance;
            }
            else
            {
                throw new RupeeWiseException(System.Net.HttpStatusCode.BadRequest, $"WithdrawBankAmountAsync: Bank with the accountNumber '{accountAmountRequest.AccountNumber}' doest exists");
            }
        }

        public async Task<double> WithdrawBankAmountAsync(int paymentId, double amount)
        {
            logger.LogDebug("WithdrawBankAmountAsync called with {amount} for {paymentId}", amount, paymentId);
            BankMaster? bank = await repository.GetTrackedBankMasterQueryable().Where(b => b.Id == paymentId).FirstOrDefaultAsync();
            if (bank != null)
            {
                bank.Balance -= amount;
                logger.LogDebug("WithdrawBankAmountAsync updated balance {balance} for paymentId {paymentId}", bank.Balance, paymentId);
                return bank.Balance;
            }
            else
            {
                throw new RupeeWiseException(System.Net.HttpStatusCode.BadRequest, $"WithdrawBankAmountAsync: Bank with the paymentId '{paymentId}' doest exists");
            }
        }

        public Task<Dictionary<string, double>> TransferBankAmountAsync(TransferRequest transferRequest)
        {
            return repository.ExecuteInTransactionAsync(() => TransferBankAmountCoreAsync(transferRequest));
        }

        private async Task<Dictionary<string, double>> TransferBankAmountCoreAsync(TransferRequest transferRequest)
        {
            logger.LogDebug("TransferBankAmount called to transfer {transferAmount} from {fromBankAccount} to {toBankAccount}", transferRequest.Amount, transferRequest.FromBankAccount, transferRequest.ToBankAccount);
            BankMaster? fromBank = await repository.GetTrackedBankMasterQueryable().Where(b => b.AccountNumber == transferRequest.FromBankAccount).FirstOrDefaultAsync();
            BankMaster? toBank = await repository.GetTrackedBankMasterQueryable().Where(b => b.AccountNumber == transferRequest.ToBankAccount).FirstOrDefaultAsync();
            if(fromBank != null && toBank != null)
            {
                fromBank.Balance -= transferRequest.Amount;
                toBank.Balance += transferRequest.Amount;
                await repository.SaveAsync();

                logger.LogDebug("TransferBankAmount transferred {transferAmount} from {fromBankAccount} to {toBankAccount}", transferRequest.Amount, transferRequest.FromBankAccount, transferRequest.ToBankAccount);

                return new Dictionary<string, double>
                {
                    {fromBank.AccountNumber, fromBank.Balance},
                    {toBank.AccountNumber, toBank.Balance}
                };
            }
            else
            {
                throw new RupeeWiseException(System.Net.HttpStatusCode.BadRequest, $"TransferBankAmountAsync failed: One or both bank accounts do not exist. FromAccount: {transferRequest.FromBankAccount}, ToAccount: {transferRequest.ToBankAccount}");
            }
        }

        public async Task DeleteBankInfoAsync(string accountNumber)
        {
            logger.LogInformation("DeleteBankInfoAsync called for AccountNumber {AccountNumber}", accountNumber);
            BankMaster? bank = await repository.GetTrackedBankMasterQueryable().Where(b => b.AccountNumber == accountNumber).FirstOrDefaultAsync();
            if(bank != null)
            {
                repository.RemoveBank(bank);
                await repository.SaveAsync();
                logger.LogInformation("DeleteBankInfoAsync completed for AccountNumber {AccountNumber}", accountNumber);
            }
            else
            {
                throw new RupeeWiseException(System.Net.HttpStatusCode.BadRequest, $"DeleteBankInfoAsync: Bank with the '{accountNumber}' accountNumber doest exists");
            }              
        }
    }
}
