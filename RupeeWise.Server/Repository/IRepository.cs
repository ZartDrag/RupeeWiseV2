using RupeeWise.Server.DAO;

namespace RupeeWise.Server.Repository
{
    public interface IRepository
    {
        Task InsertCardInfoAsync(CardMaster cardInfo);
        
        Task SaveAsync();

        IQueryable<CardMaster> GetCardMasterQueryable();

        IQueryable<CardMaster> GetTrackedCardMasterQueryable();

        Task DeleteCardAsync(string cardNumber);


        Task InsertBankInfoAsync(BankMaster bankInfo);
        IQueryable<BankMaster> GetTrackedBankMasterQueryable();

        IQueryable<BankMaster> GetBankMasterQueryable();

        Task DeleteBankAsync(string accountNumber);

        IQueryable<ExpenseGroupMaster> GetTrackedExpenseGroupMasterQueryable();

        Task InsertExpenseGroupsInfoAsync(List<ExpenseGroupMaster> expenseGroupsInfo);

        IQueryable<ExpenseGroupMaster> GetExpenseGroupMasterQueryable();
        Task DeleteExpenseGroupAsync(string expenseGroupName);

        Task InsertCashInfoAsync(CashMaster cashInfo);
        IQueryable<CashMaster> GetCashMasterQueryable();
        IQueryable<CashMaster> GetTrackedCashMasterQueryable();
        Task DeleteCashAsync(int cashId);
    }
}
