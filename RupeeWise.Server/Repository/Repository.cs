using Microsoft.EntityFrameworkCore;
using RupeeWise.Server.DAO;
using System.Net;

namespace RupeeWise.Server.Repository
{
    public class Repository(RupeeWiseDbContext _dbContext, ILogger<Repository> _logger) : IRepository
    {
        public async Task SaveAsync()
        {
            try
            {
                await _dbContext.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                _logger.LogWarning("Balance update conflict");
                throw new RupeeWiseException(HttpStatusCode.Conflict, "The balance was updated by another request.");
            }
        }

        public Task ExecuteInTransactionAsync(Func<Task> action)
        {
            return ExecuteInTransactionAsync(async () =>
            {
                await action();
                return true;
            });
        }

        public async Task<T> ExecuteInTransactionAsync<T>(Func<Task<T>> action)
        {
            var strategy = _dbContext.Database.CreateExecutionStrategy();
            return await strategy.ExecuteAsync(async () =>
            {
                await using var transaction = await _dbContext.Database.BeginTransactionAsync();
                try
                {
                    var result = await action();
                    await transaction.CommitAsync();
                    return result;
                }
                catch (Exception)
                {
                    try
                    {
                        await transaction.RollbackAsync();
                    }
                    catch (Exception rollbackException)
                    {
                        _logger.LogWarning(rollbackException, "Transaction rollback failed");
                    }

                    _dbContext.ChangeTracker.Clear();
                    throw;
                }
            });
        }

        public Task<bool> HasUserOnboardingAsync()
        {
            return _dbContext.UserOnboardings.AnyAsync();
        }

        public Task InsertUserOnboardingAsync(UserOnboarding onboarding)
        {
            _dbContext.UserOnboardings.Add(onboarding);
            return Task.CompletedTask;
        }

        //Card
        public IQueryable<CardMaster> GetCardMasterQueryable()
        {
            return _dbContext.CardMasters.AsNoTracking();
        }

        public IQueryable<CardMaster> GetTrackedCardMasterQueryable()
        {
            return _dbContext.CardMasters;
        }

        public async Task DeleteCardAsync(string cardNumber)
        {
            await _dbContext.CardMasters.Where(c => c.CardNumber == cardNumber).ExecuteDeleteAsync();
        }

        public async Task InsertCardInfoAsync(CardMaster cardInfo)
        {
            await _dbContext.CardMasters.AddAsync(cardInfo);
        }

        public void RemoveCard(CardMaster card)
        {
            _dbContext.CardMasters.Remove(card);
        }

        //Bank
        public IQueryable<BankMaster> GetBankMasterQueryable()
        {
            return _dbContext.BankMasters.AsNoTracking();
        }
        public IQueryable<BankMaster> GetTrackedBankMasterQueryable()
        {
            return _dbContext.BankMasters;
        }

        public async Task InsertBankInfoAsync(BankMaster bankInfo)
        {
            await _dbContext.BankMasters.AddAsync(bankInfo);
        }

        public async Task DeleteBankAsync(string accountNumber)
        {
            await _dbContext.BankMasters.Where(b => b.AccountNumber == accountNumber).ExecuteDeleteAsync();
        }

        public void RemoveBank(BankMaster bank)
        {
            _dbContext.BankMasters.Remove(bank);
        }

        //ExpenseGroup
        public IQueryable<ExpenseGroupMaster> GetTrackedExpenseGroupMasterQueryable()
        {
            return _dbContext.ExpenseGroupMasters;
        }

        public IQueryable<ExpenseGroupMaster> GetExpenseGroupMasterQueryable()
        {
            return _dbContext.ExpenseGroupMasters.AsNoTracking();
        }

        public async Task InsertExpenseGroupsInfoAsync(List<ExpenseGroupMaster> expenseGroupsInfo)
        {
            await _dbContext.AddRangeAsync(expenseGroupsInfo);
        }

        public async Task DeleteExpenseGroupAsync(string expenseGroupName)
        {
            await _dbContext.ExpenseGroupMasters.Where(e => e.Name == expenseGroupName).ExecuteDeleteAsync();
        }

        //Cash
        public async Task InsertCashInfoAsync(CashMaster cashInfo)
        {
            await _dbContext.CashMasters.AddAsync(cashInfo);
        }

        public IQueryable<CashMaster> GetCashMasterQueryable()
        {
            return _dbContext.CashMasters.AsNoTracking();
        }
        public IQueryable<CashMaster> GetTrackedCashMasterQueryable()
        {
            return _dbContext.CashMasters;
        }
        public async Task DeleteCashAsync(int cashId)
        {
            await _dbContext.CashMasters.Where(c=> c.Id == cashId).ExecuteDeleteAsync(); 
        }

        public Task<CashMaster?> FindCashAsync(int cashId)
        {
            return _dbContext.CashMasters.FirstOrDefaultAsync(cash => cash.Id == cashId);
        }
        public void RemoveCash(CashMaster cash)
        {
            _dbContext.CashMasters.Remove(cash);
        }

        //Expense
        public async Task InsertExpenseInfoAsync(ExpenseMaster expenseMaster)
        {
            await _dbContext.ExpenseMasters.AddAsync(expenseMaster);
        }

        public IQueryable<ExpenseMaster> GetExpenseMasterQueryable()
        {
            return _dbContext.ExpenseMasters.AsNoTracking();
        }

        public IQueryable<ExpenseMaster> GetTrackedExpenseMasterQueryable()
        {
            return _dbContext.ExpenseMasters;
        }
        public async Task DeleteExpenseAsync(int expenseId)
        {
            await _dbContext.ExpenseMasters.Where(e => e.Id == expenseId).ExecuteDeleteAsync();
        }

        public void RemoveExpense(ExpenseMaster expense)
        {
            _dbContext.ExpenseMasters.Remove(expense);
        }
    }
}
