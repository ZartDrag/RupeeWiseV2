using Microsoft.EntityFrameworkCore;
using RupeeWise.Server.DAO;

namespace RupeeWise.Server.Repository
{
    public interface IRepository
    {
        Task SaveAsync();

        //Card
        Task InsertCardInfoAsync(CardMaster cardInfo);

        IQueryable<CardMaster> GetCardMasterQueryable();

        IQueryable<CardMaster> GetTrackedCardMasterQueryable();

        Task DeleteCardAsync(string cardNumber);


        //Bank
        Task InsertBankInfoAsync(BankMaster bankInfo);
        IQueryable<BankMaster> GetTrackedBankMasterQueryable();

        IQueryable<BankMaster> GetBankMasterQueryable();

        Task DeleteBankAsync(string accountNumber);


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


        //Expense
        Task InsertExpenseInfoAsync(ExpenseMaster expenseMaster);
        IQueryable<ExpenseMaster> GetExpenseMasterQueryable();
        IQueryable<ExpenseMaster> GetTrackedExpenseMasterQueryable();
        void RemoveExpense(ExpenseMaster expense);
        Task DeleteExpenseAsync(int expenseId);
    }
}
