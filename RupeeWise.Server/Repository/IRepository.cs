using Microsoft.EntityFrameworkCore;
using RupeeWise.Server.DAO;

namespace RupeeWise.Server.Repository
{
    public interface IRepository
    {
        Task SaveAsync();
        Task ExecuteInTransactionAsync(Func<Task> action);
        Task<T> ExecuteInTransactionAsync<T>(Func<Task<T>> action);
        Task<bool> HasUserOnboardingAsync();
        Task InsertUserOnboardingAsync(UserOnboarding onboarding);

        //Card
        Task InsertCardInfoAsync(CardMaster cardInfo);

        IQueryable<CardMaster> GetCardMasterQueryable();

        IQueryable<CardMaster> GetTrackedCardMasterQueryable();

        Task DeleteCardAsync(string cardNumber);

        void RemoveCard(CardMaster card);

        //Bank
        Task InsertBankInfoAsync(BankMaster bankInfo);
        IQueryable<BankMaster> GetTrackedBankMasterQueryable();

        IQueryable<BankMaster> GetBankMasterQueryable();

        Task DeleteBankAsync(string accountNumber);

        void RemoveBank(BankMaster bank);


        //ExpenseGroup
        IQueryable<ExpenseGroupMaster> GetTrackedExpenseGroupMasterQueryable();

        Task InsertExpenseGroupsInfoAsync(List<ExpenseGroupMaster> expenseGroupsInfo);

        IQueryable<ExpenseGroupMaster> GetExpenseGroupMasterQueryable();
        Task DeleteExpenseGroupAsync(string expenseGroupName);


        //Cash
        Task InsertCashInfoAsync(CashMaster cashInfo);
        IQueryable<CashMaster> GetCashMasterQueryable();
        IQueryable<CashMaster> GetTrackedCashMasterQueryable();
        Task DeleteCashAsync(int cashId);

        Task<CashMaster?> FindCashAsync(int cashId);
        void RemoveCash(CashMaster cash);

        //Expense
        Task InsertExpenseInfoAsync(ExpenseMaster expenseMaster);
        IQueryable<ExpenseMaster> GetExpenseMasterQueryable();
        IQueryable<ExpenseMaster> GetTrackedExpenseMasterQueryable();
        void RemoveExpense(ExpenseMaster expense);
        Task DeleteExpenseAsync(int expenseId);
    }
}
