using RupeeWise.Server.DTO;

namespace RupeeWise.Server.Interfaces
{
    public interface IExpenseGroupCommands
    {
        Task<int> AddUpdateExpenseGroupAsync(ExpenseGroupInfo expenseGroupInfo);
        Task DeleteExpenseGroupInfoAsync(string expenseGroupName);
        Task AddDefaultExpenseGroupsAsync();
    }
}
